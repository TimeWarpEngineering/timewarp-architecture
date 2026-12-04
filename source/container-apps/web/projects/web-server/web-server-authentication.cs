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
// ConfigureServices: any signed-in identity-session cookie — see IdentitySessionDefaults.AuthenticatedPolicy's Design region for why this is deliberately not an admin/role-based policy. Round-1 review M4 (nit): this explicit AddAuthenticationSchemes(IdentitySessionDefaults.Scheme) restriction is WHY roles endpoints get a clean 401 for an unauthenticated request. A bare fail-closed [ApiEndpoint] with no marker at all (only reachable if TWA0013 is suppressed) has no policy to restrict the scheme — it falls through to ASP.NET Core's DEFAULT authentication scheme (always identity-session; RFC 219 D10 retired the 104-021 Entra-as-default branch). identity-session cookie events return 401/403. The clean-401 property specifically belongs to an explicit scheme-restricted policy like this one, not to the bare fail-closed default.
// ConfigureServices: mock-identity-session: fail-closed header auth for closed-box BFF; handler returns NoResult when mock is off, so Production/normal Dev are unchanged.
// ConfigureServices: /003/006: permission-centric policies (policy name == PermissionIds). Admin, credential, agent identity, and metered-demo contracts use PermissionIds; schemes stay on [EndpointAuthorize(AuthenticationSchemes)]. Agent scope→permission expansion is in PermissionEvaluator (IAgentPermissionScopeSource → IAgentCallerContext). SPA uses AddPermissionClaimPolicies separately. IDE0200 wants a method group. TWA0024 only sees the call PermissionPolicyRegistration.AddPermissionPolicies(options), so the lambda stays.
// ConfigurePermissionEvaluation: effective roles plus request claims (PrincipalRoleClaimsTransformation still projects roles for diagnostics). The resolver is scoped so it can resolve EfPrincipalRoleStore under postgres without a captive dependency. PermissionRequirementHandler is the server enforcement path, always via IPermissionEvaluator (scheme-aware expansion of roles to permissions). The SPA projects GetCurrentSession.Permissions as claims.
// PreferHostedIdentitySessionState: last registration wins — prefer cookie principal during hosted prerender. Only when SPA registered IdentitySessionAuthenticationStateProvider (not mock / Entra).
// AddAuthenticationSchemes: RFC 219 D10: identity-session is always DefaultScheme. Entra is a named OIDC scheme when SignInOptions lists Microsoft365 — never AddMicrosoftIdentityWebAppAuthentication (that helper steals DefaultScheme). The list is read from configuration here so scheme registration does not wait on options validation.
// AddAuthenticationSchemes: Dual-mode challenge: non-API HTML/page deep links 302 to /Login?returnUrl=… so the SPA and task-153 client flow can run; /api/… stays 401 (contract seam). Forbid is always 403 — authenticated-but-insufficient policy must not bounce to Login. Classification SSOT: IdentitySessionCookieChallenge.
// AddAuthenticationSchemes: Closed-box mock principal: always registered; handler is fail-closed (Development/Testing + Authentication:UseMock + header). Listed on AuthenticatedPolicy.
#endregion

namespace TimeWarp.Architecture.Web.Server;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using TimeWarp.Architecture.Features;
using TimeWarp.Architecture.Features.Admin.Principals;
using TimeWarp.Architecture.Features.Identity;
using TimeWarp.Architecture.Features.Identity.Application;

internal static class WebServerAuthentication
{
  internal static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    serviceCollection.AddCascadingAuthenticationState();
    serviceCollection.AddAuthorizationBuilder()
      .AddPolicy
      (
        IdentitySessionDefaults.AuthenticatedPolicy,
        policy => policy
          .AddAuthenticationSchemes(IdentitySessionDefaults.Scheme, MockIdentityPrincipalHandler.SchemeName)
          .RequireAuthenticatedUser()
      );
#pragma warning disable IDE0200
    serviceCollection.AddAuthorization(options =>
      PermissionPolicyRegistration.AddPermissionPolicies(options));
#pragma warning restore IDE0200
    AddAuthenticationSchemes(serviceCollection, configuration);
  }

  internal static void ConfigurePermissionEvaluation(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    serviceCollection.Configure<BootstrapAdministratorOptions>(
      configuration.GetSection("Authentication"));
    serviceCollection.AddScoped<IEffectiveRolesResolver, EffectiveRolesResolver>();
    serviceCollection.AddScoped<IPermissionEvaluator, PermissionEvaluator>();
    serviceCollection.AddScoped<IAuthorizationHandler, PermissionRequirementHandler>();
    serviceCollection.AddScoped<IClaimsTransformation, PrincipalRoleClaimsTransformation>();
  }

  internal static void PreferHostedIdentitySessionState(IServiceCollection serviceCollection)
  {
    if (serviceCollection.Any(static d =>
          d.ServiceType == typeof(AuthenticationStateProvider)
          && d.ImplementationType == typeof(IdentitySessionAuthenticationStateProvider)))
    {
      serviceCollection.AddScoped<AuthenticationStateProvider, HostedIdentitySessionAuthenticationStateProvider>();
    }
  }

  private static void AddAuthenticationSchemes(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    bool microsoft365Listed = SignInOptions.ConfigurationLists(configuration, SignInMethod.Microsoft365);

    serviceCollection.AddSingleton<IValidateOptions<EntraAuthenticationOptions>, EntraAuthenticationOptionsStartupValidator>();
    serviceCollection.AddOptions<EntraAuthenticationOptions>()
      .Bind(configuration.GetSection(EntraAuthenticationOptions.SectionKey))
      .ValidateOnStart();

    AuthenticationBuilder authenticationBuilder = serviceCollection.AddAuthentication(IdentitySessionDefaults.Scheme);

    authenticationBuilder
      .AddCookie(IdentitySessionDefaults.Scheme, options =>
      {
        options.Cookie.Name = IdentitySessionDefaults.CookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(24);
        options.Events.OnRedirectToLogin = context =>
        {
          if (IdentitySessionCookieChallenge.ShouldRedirectToLogin(context.Request))
          {
            context.Response.Redirect(
              IdentitySessionCookieChallenge.BuildLoginRedirectTarget(context.Request));
          }
          else
          {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
          }

          return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
          context.Response.StatusCode = StatusCodes.Status403Forbidden;
          return Task.CompletedTask;
        };
        options.Events.OnValidatePrincipal = async context =>
        {
          IPrincipalStore principalStore = context.HttpContext.RequestServices.GetRequiredService<IPrincipalStore>();
          string? claimValue = context.Principal?.FindFirstValue(IdentitySessionDefaults.PrincipalIdClaimType);
          if (!Guid.TryParse(claimValue, out Guid guid) || guid == Guid.Empty)
          {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentitySessionDefaults.Scheme);
            return;
          }

          Principal? principal = await principalStore.GetPrincipalAsync(
            PrincipalId.From(guid),
            context.HttpContext.RequestAborted);
          if (principal?.IsActive != true)
          {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentitySessionDefaults.Scheme);
          }
        };
      })
      .AddScheme<AuthenticationSchemeOptions, AgentTokenAuthenticationHandler>(AgentTokenDefaults.Scheme, _ => { })
      .AddScheme<AuthenticationSchemeOptions, MockIdentityPrincipalHandler>(MockIdentityPrincipalHandler.SchemeName, _ => { });

    serviceCollection.AddScoped<EntraTicketProcessor>();
    if (microsoft365Listed)
    {
      EntraAuthenticationRegistration.AddNamedEntraScheme(authenticationBuilder, configuration);
    }
  }
}
