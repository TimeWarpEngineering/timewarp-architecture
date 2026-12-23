#region Purpose
// Bind short-lived delegated Graph authorization to the administrator's local browser session.
#endregion

#region Design
// The cross-site form_post callback cannot depend on the Lax identity cookie. It deposits a
// one-use handle. Only the initiating local cookie can redeem it, after a fresh permission check.
// Never sign the provisioning identity into the application or serialize its tokens to cookies.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class EntraProvisioningEndpoints
{
  private const string Route = "/admin/entra-provisioning";
  private const string Handle = "__Host-entra-provisioning";
  private const string Graph = "https://graph.microsoft.com/";
  private const string Write = "Application.ReadWrite.All";
  private const string Read = "Application.Read.All";
  private sealed record Grant(string Session, string Token, string? Revision);

  internal static void Register(WebApplicationBuilder webApplicationBuilder)
  {
    IConfigurationSection configurationSection = webApplicationBuilder.Configuration.GetSection("EntraProvisioning");
    if (!configurationSection.GetValue<bool>("Enabled")) return;
    EntraProvisioning entraProvisioning = new(webApplicationBuilder.Configuration);
    webApplicationBuilder.Services.AddSingleton(entraProvisioning);
    webApplicationBuilder.Services.AddMemoryCache();
    string home = Guid.Parse(configurationSection["Home"]!).ToString();
    string origin = configurationSection["Origin"]!;
    string client = configurationSection["ClientId"]!;
    string? secret = configurationSection["ClientSecret"];
    ArgumentException.ThrowIfNullOrWhiteSpace(secret);
    foreach (string scope in new[] { Read, Write })
    {
      string callback = "/signin-provisioning-" + (scope == Read ? "read" : "write");
      webApplicationBuilder.Services.AddAuthentication().AddOpenIdConnect(scope, openIdConnectOptions =>
      {
        openIdConnectOptions.Authority = $"https://login.microsoftonline.com/{home}/v2.0";
        openIdConnectOptions.ClientId = client;
        openIdConnectOptions.ClientSecret = secret;
        openIdConnectOptions.CallbackPath = callback;
        openIdConnectOptions.SignInScheme = IdentitySessionDefaults.Scheme;
        openIdConnectOptions.ResponseType = "code";
        openIdConnectOptions.ResponseMode = "form_post";
        openIdConnectOptions.UsePkce = true;
        openIdConnectOptions.MapInboundClaims = false;
        openIdConnectOptions.Scope.Clear();
        openIdConnectOptions.Scope.Add("openid");
        openIdConnectOptions.Scope.Add(Graph + scope);
        openIdConnectOptions.Prompt = "select_account";
        openIdConnectOptions.RemoteAuthenticationTimeout = TimeSpan.FromMinutes(10);
        openIdConnectOptions.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
        openIdConnectOptions.NonceCookie.SecurePolicy = CookieSecurePolicy.Always;
        openIdConnectOptions.Events.OnRedirectToIdentityProvider = redirectContext =>
        {
          redirectContext.ProtocolMessage.RedirectUri = origin + callback;
          return Task.CompletedTask;
        };
        openIdConnectOptions.Events.OnAuthorizationCodeReceived = authorizationCodeReceivedContext =>
        {
          authorizationCodeReceivedContext.TokenEndpointRequest!.RedirectUri = origin + callback;
          return Task.CompletedTask;
        };
        openIdConnectOptions.Events.OnTokenResponseReceived = tokenResponseReceivedContext =>
        {
          OpenIdConnectMessage openIdConnectMessage = tokenResponseReceivedContext.TokenEndpointResponse!;
          string[] scopes = (openIdConnectMessage.Scope ?? "").Split(' ');
          bool Granted(string permission) => scopes.Contains(permission, StringComparer.OrdinalIgnoreCase) ||
            scopes.Contains(Graph + permission, StringComparer.OrdinalIgnoreCase);
          if ((!Granted(scope) && !Granted(Write)) || string.IsNullOrEmpty(openIdConnectMessage.AccessToken) ||
              !int.TryParse(openIdConnectMessage.ExpiresIn, CultureInfo.InvariantCulture, out int seconds) || seconds <= 30)
          {
            tokenResponseReceivedContext.Fail("Missing delegated grant");
            return Task.CompletedTask;
          }

          tokenResponseReceivedContext.HttpContext.Items[Handle] = (openIdConnectMessage.AccessToken, DateTimeOffset.UtcNow.AddSeconds(Math.Min(seconds - 30, 600)));
          return Task.CompletedTask;
        };
        openIdConnectOptions.Events.OnTicketReceived = ticketReceivedContext =>
        {
          ticketReceivedContext.HandleResponse();
          if (ticketReceivedContext.Principal?.FindFirstValue("tid") != home ||
              ticketReceivedContext.Properties?.Items["session"] is not string session ||
              ticketReceivedContext.HttpContext.Items[Handle] is not ValueTuple<string, DateTimeOffset> token)
          {
            ticketReceivedContext.Response.StatusCode = 403;
            return Task.CompletedTask;
          }

          string handle = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
          ticketReceivedContext.HttpContext.RequestServices.GetRequiredService<IMemoryCache>()
            .Set(handle, new Grant(session, token.Item1, scope == Read ? null : ticketReceivedContext.Properties.Items["revision"]), token.Item2);
          ticketReceivedContext.Response.Cookies.Append(Handle, handle, new CookieOptions
          {
            HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/", Expires = token.Item2
          });
          ticketReceivedContext.Response.Redirect(Route);
          return Task.CompletedTask;
        };
        openIdConnectOptions.Events.OnRemoteFailure = remoteFailureContext =>
        {
          remoteFailureContext.HandleResponse();
          remoteFailureContext.Response.StatusCode = 403;
          return Task.CompletedTask;
        };
      });
    }
  }

  internal static void Map(WebApplication webApplication, Func<HttpClient>? createClient = null)
  {
    if (webApplication.Services.GetService<EntraProvisioning>() is not { } entraProvisioning) return;
    webApplication.MapMethods(Route, ["GET", "POST"], async (HttpContext httpContext) =>
    {
      httpContext.Response.Headers.CacheControl = "no-store";
      CancellationToken cancellationToken = httpContext.RequestAborted;
      AuthenticateResult authenticateResult = await httpContext.AuthenticateAsync(IdentitySessionDefaults.Scheme);
      if (!authenticateResult.Succeeded || httpContext.Request.Cookies[IdentitySessionDefaults.CookieName] is not string cookie ||
          !await httpContext.RequestServices.GetRequiredService<CallerPermissionCheck>().HasAsync(PermissionIds.SettingsWrite, cancellationToken))
      {
        return Results.Forbid();
      }

      string session = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cookie)));
      IAntiforgery antiforgery = httpContext.RequestServices.GetRequiredService<IAntiforgery>();
      IMemoryCache memoryCache = httpContext.RequestServices.GetRequiredService<IMemoryCache>();
      try
      {
        if (HttpMethods.IsGet(httpContext.Request.Method))
          return Results.Json(new { status = entraProvisioning.Status(), token = antiforgery.GetAndStoreTokens(httpContext).RequestToken });
        if (!await antiforgery.IsRequestValidAsync(httpContext) || !httpContext.Request.HasFormContentType) return Results.BadRequest();
        IFormCollection formCollection = await httpContext.Request.ReadFormAsync(cancellationToken);
        string action = formCollection["action"].ToString();
        string? handle = httpContext.Request.Cookies[Handle];
        Grant? grant = null;
        if (handle is not null)
        {
          lock (memoryCache)
          {
            grant = memoryCache.Get<Grant>(handle);
            memoryCache.Remove(handle);
          }

          httpContext.Response.Cookies.Delete(Handle, new CookieOptions { Secure = true, Path = "/" });
        }

        if (action == "cancel")
        {
          memoryCache.Remove("plan:" + session);
          return Results.NoContent();
        }

        if (action is "discover" or "confirm")
        {
          string? revision = action == "confirm" ? formCollection["revision"].ToString() : null;
          if (revision is not null && memoryCache.Get<string>("plan:" + session) != revision) return Results.Conflict();
          AuthenticationProperties authenticationProperties = new();
          authenticationProperties.Items["session"] = session;
          authenticationProperties.Items["revision"] = revision;
          return Results.Challenge(authenticationProperties, [revision is null ? Read : Write]);
        }

        if (grant?.Session != session || action != (grant.Revision is null ? "plan" : "apply")) return Results.Forbid();
        if (grant.Revision is not null)
        {
          if (memoryCache.Get<string>("plan:" + session) != grant.Revision) return Results.Conflict();
          memoryCache.Remove("plan:" + session);
        }

        using HttpClient httpClient = createClient?.Invoke() ?? new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, CheckCertificateRevocationList = true });
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", grant.Token);
        EntraProvisioning.Plan plan = await entraProvisioning.ReconcileAsync(httpClient, grant.Revision, cancellationToken);
        if (grant.Revision is null) memoryCache.Set("plan:" + session, plan.Revision, TimeSpan.FromMinutes(10));
        return Results.Json(plan);
      }
      catch (HttpRequestException httpRequestException) when (httpRequestException.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
      {
        return Results.Json(new { error = "Review tenant approval and administrator access" }, statusCode: 403);
      }
      catch (Exception exception) when (exception is HttpRequestException or IOException or CryptographicException or
        UnauthorizedAccessException or JsonException or InvalidOperationException or OperationCanceledException)
      {
        return Results.Conflict(new { error = "Check protected state and rediscover before retrying" });
      }
    }).ExcludeFromDescription();
  }
}
