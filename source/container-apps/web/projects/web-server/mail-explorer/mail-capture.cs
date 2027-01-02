#region Purpose
// Authorize the browser session and observe successful Development sends in its own requests.
#endregion

#region Design
// This browser protocol needs an HttpOnly cookie. Fetch Metadata must affirm a same-origin
// POST even with Development CORS enabled. Use only the unscoped administrative surface.
// Never collect identity challenges or mail sent outside this authenticated request.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal sealed class MailCapture(IHttpContextAccessor httpContextAccessor) : IDevelopmentMailCapture, IDisposable
{
  private const string Cookie = "__Host-MailExplorer";
  private static readonly CookieOptions CookieOptions = new() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/" };
  private readonly MemoryCache SessionMemoryCache = new(new MemoryCacheOptions { SizeLimit = 32 });

  internal static void Register(IServiceCollection serviceCollection, string? environmentName)
  {
    if (string.Equals(environmentName, Environments.Development, StringComparison.OrdinalIgnoreCase))
    {
      serviceCollection.AddSingleton<MailCapture>();
      serviceCollection.AddSingleton<IDevelopmentMailCapture>(serviceProvider => serviceProvider.GetRequiredService<MailCapture>());
    }
  }

  public void Dispose() => SessionMemoryCache.Dispose();

  internal static async Task<PrincipalId?> OwnerAsync(HttpContext httpContext)
  {
    if (httpContext.Request.Headers.ContainsKey("X-Organization-Id") ||
        httpContext.Items["DocumentOrganizationId"] is not null ||
        httpContext.Request.Headers.ContainsKey("Authorization") ||
        RequestCallerResolver.Resolve(httpContext.User) is not { CurrentCaller.IsDelegated: false } resolvedRequestCaller ||
        !(await httpContext.AuthenticateAsync(IdentitySessionDefaults.Scheme).ConfigureAwait(false)).Succeeded ||
        !await httpContext.RequestServices.GetRequiredService<CallerPermissionCheck>()
          .HasAsync(PermissionIds.AdminAccess, httpContext.RequestAborted).ConfigureAwait(false))
    {
      return null;
    }

    return resolvedRequestCaller.CurrentCaller.ActorPrincipalId;
  }

  private static (PrincipalId, HostString, string?) Key(HttpContext httpContext, PrincipalId principalId) =>
    (principalId, httpContext.Request.Host, httpContext.Request.Cookies[Cookie]);

  public async Task CaptureAsync(EmailMessage emailMessage, string from, EmailSendResult emailSendResult)
  {
    HttpContext? httpContext = httpContextAccessor.HttpContext;
    if (httpContext?.Request.Cookies.ContainsKey(Cookie) != true ||
        (!emailMessage.IsFeedback && !httpContext.Request.Path.Equals("/api/admin/mail/test", StringComparison.OrdinalIgnoreCase)))
    {
      return;
    }

    if (await OwnerAsync(httpContext).ConfigureAwait(false) is PrincipalId principalId &&
        SessionMemoryCache.TryGetValue(Key(httpContext, principalId), out MailSession? mailSession) && mailSession is not null)
    {
      await mailSession.CaptureAsync(emailMessage, from, emailSendResult).ConfigureAwait(false);
    }
  }

  internal static async Task<IResult> ExecuteAsync(HttpContext httpContext, MailExplorer.Request request,
    MailCapture mailCapture, IOptions<MailOptions> mailOptions)
  {
    httpContext.Response.Headers.CacheControl = "no-store";
    if (httpContext.Request.Headers["Sec-Fetch-Site"] != "same-origin" ||
        await OwnerAsync(httpContext).ConfigureAwait(false) is not PrincipalId principalId)
    {
      return Results.StatusCode(StatusCodes.Status403Forbidden);
    }

    if (mailOptions.Value.Sender != MailOptions.DevelopmentSender)
    {
      return Results.Ok(new MailExplorer.View(false, false, []));
    }

    (PrincipalId, HostString, string?) key = Key(httpContext, principalId);
    if (request.Action == "clear")
    {
      mailCapture.SessionMemoryCache.Remove(key);
      httpContext.Response.Cookies.Delete(Cookie, CookieOptions);
      return Results.Ok(new MailExplorer.View(true, false, []));
    }

    if (!mailCapture.SessionMemoryCache.TryGetValue(key, out MailSession? mailSession) || mailSession is null)
    {
      if (request.Action != "start") return Results.Ok(new MailExplorer.View(true, false, []));
      string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
      mailSession = new MailSession();
      mailCapture.SessionMemoryCache.Set((principalId, httpContext.Request.Host, token), mailSession,
        new MemoryCacheEntryOptions { Size = 1, AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(20) });
      httpContext.Response.Cookies.Append(Cookie, token, CookieOptions);
      return Results.Ok(new MailExplorer.View(true, true, []));
    }

    return Results.Ok(await mailSession.ExecuteAsync(request).ConfigureAwait(false));
  }
}
