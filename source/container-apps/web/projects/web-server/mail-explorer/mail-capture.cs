#region Purpose
// Authorize the browser session and observe successful Development sends in its own requests.
#endregion

#region Design
// The circuit forwards the sign-in ticket, even when capture starts after the circuit.
// Keep a per-login identifier across sliding renewals. Older tickets use a cookie digest. Fetch Metadata must affirm a same-origin
// POST even with Development CORS enabled. Use only the unscoped administrative surface.
// Never collect identity challenges or mail sent outside this authenticated request.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal sealed class MailCapture(IHttpContextAccessor httpContextAccessor) : IDevelopmentMailCapture, IDisposable
{
  private const string SessionProperty = "MailExplorer.Session";
  private readonly Lock SessionCreationLock = new();
  private readonly MemoryCache SessionMemoryCache = new(new MemoryCacheOptions { SizeLimit = 32 });

  internal static void Register(IServiceCollection serviceCollection, string? environmentName)
  {
    if (string.Equals(environmentName, Environments.Development, StringComparison.OrdinalIgnoreCase))
    {
      serviceCollection.PostConfigure<CookieAuthenticationOptions>(
        IdentitySessionDefaults.Scheme, cookieAuthenticationOptions =>
        {
          Func<CookieSigningInContext, Task> signingIn = cookieAuthenticationOptions.Events.OnSigningIn;
          cookieAuthenticationOptions.Events.OnSigningIn = async cookieSigningInContext =>
          {
            await signingIn(cookieSigningInContext).ConfigureAwait(false);
            cookieSigningInContext.Properties.Items[SessionProperty] = Guid.NewGuid().ToString("N");
          };
        });
      serviceCollection.AddSingleton<MailCapture>();
      serviceCollection.AddSingleton<IDevelopmentMailCapture>(serviceProvider => serviceProvider.GetRequiredService<MailCapture>());
    }
  }

  internal static void Map(WebApplication webApplication)
  {
    webApplication.Use(async (httpContext, nextRequestDelegate) =>
    {
      if (httpContext.Request.Path.StartsWithSegments(MailExplorer.Route, StringComparison.OrdinalIgnoreCase) &&
          (!webApplication.Environment.IsDevelopment() || await MailCapture.OwnerAsync(httpContext).ConfigureAwait(false) is null))
      {
        httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
      }

      await nextRequestDelegate(httpContext).ConfigureAwait(false);
    });
    if (webApplication.Environment.IsDevelopment())
    {
      webApplication.MapPost(MailExplorer.SessionPath, MailCapture.ExecuteAsync)
        .RequireAuthorization(PermissionIds.AdminAccess).ExcludeFromDescription();
    }
  }

  public void Dispose() => SessionMemoryCache.Dispose();

  internal static async Task<(PrincipalId, string)?> OwnerAsync(HttpContext httpContext)
  {
    if (httpContext.Request.Headers.ContainsKey("X-Organization-Id") ||
        httpContext.Items["DocumentOrganizationId"] is not null ||
        httpContext.Request.Headers.ContainsKey("Authorization") ||
        RequestCallerResolver.Resolve(httpContext.User) is not { CurrentCaller.IsDelegated: false } resolvedRequestCaller ||

        !await httpContext.RequestServices.GetRequiredService<CallerPermissionCheck>()
          .HasAsync(PermissionIds.AdminAccess, httpContext.RequestAborted).ConfigureAwait(false))
    {
      return null;
    }

    AuthenticateResult authenticateResult = await httpContext.AuthenticateAsync(IdentitySessionDefaults.Scheme).ConfigureAwait(false);
    if (!authenticateResult.Succeeded) return null;
    if (authenticateResult.Properties?.GetString(SessionProperty) is not string session)
    {
      if (httpContext.Request.Cookies[IdentitySessionDefaults.CookieName] is not string cookie) return null;
      session = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(cookie)));
    }

    return (resolvedRequestCaller.CurrentCaller.ActorPrincipalId, session);
  }

  public async Task CaptureAsync(EmailMessage emailMessage, string from, EmailSendResult emailSendResult)
  {
    HttpContext? httpContext = httpContextAccessor.HttpContext;
    if (httpContext is null || SessionMemoryCache.Count == 0 ||
        (!emailMessage.IsFeedback && !httpContext.Request.Path.Equals("/" + Features.Admin.Mail.SendTestMail.Command.RouteTemplate, StringComparison.OrdinalIgnoreCase)))
    {
      return;
    }

    if (await OwnerAsync(httpContext).ConfigureAwait(false) is { } key &&
        SessionMemoryCache.TryGetValue(key, out MailSession? mailSession) && mailSession is not null)
    {
      await mailSession.CaptureAsync(emailMessage, from, emailSendResult).ConfigureAwait(false);
    }
  }

  internal static async Task<IResult> ExecuteAsync(HttpContext httpContext, MailExplorer.Request request,
    MailCapture mailCapture, IOptions<MailOptions> mailOptions)
  {
    httpContext.Response.Headers.CacheControl = "no-store";
    if (httpContext.Request.Headers["Sec-Fetch-Site"] != "same-origin" ||
        await OwnerAsync(httpContext).ConfigureAwait(false) is not { } key)
    {
      return Results.StatusCode(StatusCodes.Status403Forbidden);
    }

    if (mailOptions.Value.Sender != MailOptions.DevelopmentSender)
    {
      return Results.Ok(new MailExplorer.View(false, false, []));
    }

    if (!Enum.IsDefined(request.Operation)) return Results.BadRequest();
    MailSession? mailSession;
    lock (mailCapture.SessionCreationLock)
    {
      if (request.Operation == MailExplorer.Operation.Clear)
      {
        mailCapture.SessionMemoryCache.Remove(key);
        return Results.Ok(new MailExplorer.View(true, false, []));
      }

      if (!mailCapture.SessionMemoryCache.TryGetValue(key, out mailSession) || mailSession is null)
      {
        if (request.Operation != MailExplorer.Operation.Start) return Results.Ok(new MailExplorer.View(true, false, []));
        mailSession = new MailSession();
        mailCapture.SessionMemoryCache.Set(key, mailSession,
          new MemoryCacheEntryOptions { Size = 1, AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(20) });
      }
    }

    return Results.Ok(await mailSession.ExecuteAsync(request).ConfigureAwait(false));
  }
}
