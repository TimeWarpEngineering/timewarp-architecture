#region Purpose
// Web.Server authentication schemes and authorization policies, and the server-side permission evaluation.
#endregion

#region Design
// Task 154: identity-session cookie OnRedirectToLogin is dual-mode — HTML/page deep links 302 to
// /Login?returnUrl=…; /api challenges stay 401. Classification SSOT:
// IdentitySessionCookieChallenge (platform/identity-host). Forbid always 403 (never Login).
// Task 183: after Web.Spa.Program.ConfigureServices, re-register AuthenticationStateProvider as
// HostedIdentitySessionAuthenticationStateProvider so prerender uses HttpContext.User (cookie)
// instead of an anonymous session self-call — see that type's Design region.
// Task 230: identity-session OnValidatePrincipal rejects bad PrincipalId claims and inactive/
// merged principals, then SignOutAsync(IdentitySessionDefaults.Scheme) so the stale cookie is
// cleared once instead of re-validated on every request.
// ConfigureServices: any signed-in identity-session cookie. See
// IdentitySessionDefaults.AuthenticatedPolicy for why this is not an admin or role policy.
// The explicit AddAuthenticationSchemes restriction is why roles endpoints return 401 for an
// unauthenticated request. A bare fail-closed endpoint with no marker, reachable only if
// TWA0013 is suppressed, has no policy to restrict the scheme, so it uses the default scheme,
// which is identity-session. Cookie events return 401 or 403. The clean 401 belongs to an
// explicit scheme-restricted policy, not to the bare fail-closed default.
// ConfigureServices: mock-identity-session: fail-closed header auth for closed-box BFF; handler
// returns NoResult when mock is off, so Production/normal Dev are unchanged.
// ConfigureServices: permission-centric policies (policy name == PermissionIds). Admin,
// credential, agent identity, and metered-demo contracts use PermissionIds; schemes stay on
// [EndpointAuthorize(AuthenticationSchemes)]. Agent scope→permission expansion is in
// PermissionEvaluator (IAgentPermissionScopeSource → IAgentCallerContext). SPA uses
// AddPermissionClaimPolicies separately. IDE0200 wants a method group. TWA0024 only sees the call
// PermissionPolicyRegistration.AddPermissionPolicies(options), so the lambda stays.
// ConfigurePermissionEvaluation: effective roles plus request claims
// (PrincipalRoleClaimsTransformation still projects roles for diagnostics). The resolver is scoped
// so it can resolve EfPrincipalRoleStore under postgres without a captive dependency.
// PermissionRequirementHandler is the server enforcement path, always via IPermissionEvaluator
// (scheme-aware expansion of roles to permissions). The SPA projects GetCurrentSession.Permissions
// as claims.
// PreferHostedIdentitySessionState: last registration wins — prefer cookie principal during hosted
// prerender. Only when SPA registered IdentitySessionAuthenticationStateProvider (not mock /
// Entra).
// AddAuthenticationSchemes: identity-session is always DefaultScheme. Entra is a named
// OIDC scheme when Authentication:Entra:ClientId is set (EntraAuthenticationOptions.IsWiredIn) —
// never AddMicrosoftIdentityWebAppAuthentication (that helper steals DefaultScheme). The client id
// is read from raw configuration here so scheme registration does not wait on options validation.
// AddAuthenticationSchemes: Dual-mode challenge: non-API HTML/page deep links 302 to
// /Login?returnUrl=… so the SPA client sign-in flow can run; /api/… stays 401 (contract seam).
// Forbid is always 403 — authenticated-but-insufficient policy must not bounce to Login.
// Classification SSOT: IdentitySessionCookieChallenge.
// AddAuthenticationSchemes: Closed-box mock principal: always registered; handler is fail-closed
// (Development/Testing + Authentication:UseMock + header). Listed on AuthenticatedPolicy.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal static class WebServerAuthentication
{
  internal static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    serviceCollection.AddCascadingAuthenticationState();
    serviceCollection.AddAuthorizationBuilder()
      .AddPolicy
      (
        IdentitySessionDefaults.AuthenticatedPolicy,
        authorizationPolicyBuilder => authorizationPolicyBuilder
          .AddAuthenticationSchemes(IdentitySessionDefaults.Scheme, MockIdentityPrincipalHandler.SchemeName)
          .RequireAuthenticatedUser()
      );
#pragma warning disable IDE0200
    serviceCollection.AddAuthorization(authorizationOptions =>
      PermissionPolicyRegistration.AddPermissionPolicies(authorizationOptions));
#pragma warning restore IDE0200
    AddAuthenticationSchemes(serviceCollection, configuration);
  }

  internal static void ConfigurePermissionEvaluation(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    serviceCollection.Configure<BootstrapAdministratorOptions>(
      configuration.GetSection("Authentication"));
    serviceCollection.AddScoped<IEffectiveRolesResolver, EffectiveRolesResolver>();
    serviceCollection.AddScoped<IPermissionEvaluator, PermissionEvaluator>();
    serviceCollection.AddScoped<DelegatedPermissionEvaluator>();
    serviceCollection.AddScoped<CallerPermissionCheck>();
    serviceCollection.AddScoped<DelegatedRightsGuard>();
    serviceCollection.AddScoped<IAuthorizationHandler, PermissionRequirementHandler>();
    serviceCollection.AddScoped<IClaimsTransformation, PrincipalRoleClaimsTransformation>();
  }

  internal static void PreferHostedIdentitySessionState(IServiceCollection serviceCollection)
  {
    if (serviceCollection.Any(static serviceDescriptor =>
          serviceDescriptor.ServiceType == typeof(AuthenticationStateProvider)
          && serviceDescriptor.ImplementationType == typeof(IdentitySessionAuthenticationStateProvider)))
    {
      serviceCollection.AddScoped<CircuitHandler, AccountLockCircuitHandler>();
      serviceCollection.AddScoped<AuthenticationStateProvider, HostedIdentitySessionAuthenticationStateProvider>();
    }
  }

  private static void AddAuthenticationSchemes(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    bool microsoft365Wired = EntraAuthenticationOptions.IsWiredIn(configuration);

    serviceCollection.AddSingleton<IValidateOptions<EntraAuthenticationOptions>, EntraAuthenticationOptionsStartupValidator>();
    serviceCollection.AddOptions<EntraAuthenticationOptions>()
      .Bind(configuration.GetSection(EntraAuthenticationOptions.SectionKey))
      .ValidateOnStart();

    serviceCollection.AddAntiforgery(antiforgeryOptions => antiforgeryOptions.Cookie.Path = "/");
    AuthenticationBuilder authenticationBuilder = serviceCollection.AddAuthentication(IdentitySessionDefaults.Scheme);

    authenticationBuilder
      .AddCookie(IdentitySessionDefaults.Scheme, cookieAuthenticationOptions =>
      {
        cookieAuthenticationOptions.Cookie.Name = IdentitySessionDefaults.CookieName;
        cookieAuthenticationOptions.Cookie.Path = "/";
        cookieAuthenticationOptions.Cookie.HttpOnly = true;
        cookieAuthenticationOptions.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        cookieAuthenticationOptions.Cookie.SameSite = SameSiteMode.Lax;
        cookieAuthenticationOptions.SlidingExpiration = true;
        cookieAuthenticationOptions.ExpireTimeSpan = TimeSpan.FromHours(24);
        cookieAuthenticationOptions.Events.OnRedirectToLogin = redirectContext =>
        {
          if (IdentitySessionCookieChallenge.ShouldRedirectToLogin(redirectContext.Request))
          {
            redirectContext.Response.Redirect(
              IdentitySessionCookieChallenge.BuildLoginRedirectTarget(redirectContext.Request));
          }
          else
          {
            redirectContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
          }

          return Task.CompletedTask;
        };
        cookieAuthenticationOptions.Events.OnRedirectToAccessDenied = redirectContext =>
        {
          redirectContext.Response.StatusCode = StatusCodes.Status403Forbidden;
          return Task.CompletedTask;
        };
        cookieAuthenticationOptions.Events.OnValidatePrincipal = async cookieValidatePrincipalContext =>
        {
          IPrincipalStore principalStore = cookieValidatePrincipalContext.HttpContext.RequestServices.GetRequiredService<IPrincipalStore>();
          string? claimValue = cookieValidatePrincipalContext.Principal?.FindFirstValue(IdentitySessionDefaults.PrincipalIdClaimType);
          if (!Guid.TryParse(claimValue, out Guid guid) || guid == Guid.Empty)
          {
            cookieValidatePrincipalContext.RejectPrincipal();
            await cookieValidatePrincipalContext.HttpContext.SignOutAsync(IdentitySessionDefaults.Scheme);
            return;
          }

          Principal? principal = await principalStore.GetPrincipalAsync(
            PrincipalId.From(guid),
            cookieValidatePrincipalContext.HttpContext.RequestAborted);
          if (principal?.IsActive != true)
          {
            cookieValidatePrincipalContext.RejectPrincipal();
            await cookieValidatePrincipalContext.HttpContext.SignOutAsync(IdentitySessionDefaults.Scheme);
          }
        };
      })
      .AddScheme<AuthenticationSchemeOptions, AgentTokenAuthenticationHandler>(AgentTokenDefaults.Scheme, _ => { })
      .AddScheme<AuthenticationSchemeOptions, MockIdentityPrincipalHandler>(MockIdentityPrincipalHandler.SchemeName, _ => { });

    serviceCollection.AddScoped<EntraTicketProcessor>();
    if (microsoft365Wired)
    {
      EntraAuthenticationRegistration.AddNamedEntraScheme(authenticationBuilder, configuration);
    }
  }
}
