#region Purpose
// Registers Entra as a named OpenID Connect scheme under identity-session default; never DefaultScheme.
#endregion

#region Design
// A top-level code redirect carries the SameSite=Lax local cookie for link session validation.
// RFC 219 D10: AddOpenIdConnect("entra") with cookieScheme left to the existing identity-session
// cookie. Do not call AddMicrosoftIdentityWebAppAuthentication — that helper steals DefaultScheme.
// OnTicketReceived always HandleResponse, then EntraTicketHttp (attach/bootstrap/sync-hit +
// SignIn identity-session + redirect). prompt=select_account on both Options.Prompt and the
// redirect-to-IdP event. MapInboundClaims=false so tid/oid/iss keep JWT names.
// IssuerValidator is always EntraIssuerValidator (organizations/common/consumers metadata issuer is
// a {tenantid} placeholder; single-tenant GUID authorities use the same tid pin). ValidateIssuer
// stays true. The challenge reads the shared policy anew. A GUID deployment needs explicit
// administrator confirmation tied to this client before widening. AzureADMyOrg rejects even
// home users at organizations. This avoids a directory read grant and keeps old sites safe.
// Each scheme owns its discovery, keys, redemption and protected state. On the shared callback
// the first handler skips unrecognized state so the original handler can finish home exchanges.
// Saving policy mid-flight never retargets a code. Ticket processing rechecks current acceptance.
// Legacy organizations/common keep their original scheme and the journal keeps its configured baseline.
// YARP and ACA terminate TLS and forward to Web.Server over http without UseForwardedHeaders
// (104-031, kept by 070-008: X-Forwarded-Host is read only for passkey RP-ID selection, never to
// rewrite scheme/host). OpenIdConnectHandler would then emit an http redirect_uri naming the
// destination host (YARP sends the destination as Host). Pin CorrelationCookie
// and NonceCookie SecurePolicy.Always so SameSite=None cookies stay Secure behind http (do not
// rely on framework defaults). PublicOrigin (when set) overrides ProtocolMessage.RedirectUri on
// challenge and on authorization-code redemption so Entra sees the browser origin.
// AuthenticationProperties.RedirectUri stays the local return path — LocalReturnUrl.Sanitize, not
// PublicOrigin.
// EntraSchemeRegistrationLogHostedService logs informational version at StartingAsync so a stale
// build is visible on boot.
// OpenIdConnectOptions defaults ClaimActions.DeleteClaim("iss") and then runs ClaimActions on
// an empty JSON payload after TokenValidated, which strips iss from the id_token identity.
// Remove that delete so TryRead sees iss. OnTokenValidated also copies SecurityToken.Issuer
// when the JWT identity omitted iss (JsonWebToken first-class Issuer property).
#endregion

namespace TimeWarp.Architecture.Features.Identity;

public static class EntraAuthenticationRegistration
{
  internal const string WorkScheme = "entra-organizations";

  public static void AddNamedEntraScheme(AuthenticationBuilder authenticationBuilder, IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(authenticationBuilder);
    ArgumentNullException.ThrowIfNull(configuration);

    authenticationBuilder.Services.AddHostedService<EntraSchemeRegistrationLogHostedService>();
    EntraAuthenticationOptions entraAuthenticationOptions = new();
    configuration.GetSection(EntraAuthenticationOptions.SectionKey).Bind(entraAuthenticationOptions);
    if (EntraAuthenticationOptions.ParseHomeTenantId(entraAuthenticationOptions.TenantId).HasValue)
    {
      Register(WorkScheme, "organizations", true);
    }

    Register(EntraLinkDefaults.Scheme, entraAuthenticationOptions.TenantId?.Trim() ?? "organizations", false);

    void Register(string scheme, string tenant, bool skipOtherScheme) =>
      authenticationBuilder.AddOpenIdConnect(scheme, openIdConnectOptions =>
      {
        openIdConnectOptions.SkipUnrecognizedRequests = skipOtherScheme;
        string instance = string.IsNullOrWhiteSpace(entraAuthenticationOptions.Instance)
          ? "https://login.microsoftonline.com"
          : entraAuthenticationOptions.Instance.TrimEnd('/');

        openIdConnectOptions.Authority = $"{instance}/{tenant}/v2.0";
        openIdConnectOptions.ClientId = entraAuthenticationOptions.ClientId;
        openIdConnectOptions.ClientSecret = entraAuthenticationOptions.ClientSecret;
        openIdConnectOptions.CallbackPath = string.IsNullOrWhiteSpace(entraAuthenticationOptions.CallbackPath) ? "/signin-oidc" : entraAuthenticationOptions.CallbackPath;
        openIdConnectOptions.ResponseType = "code";
        openIdConnectOptions.ResponseMode = "query";
        openIdConnectOptions.UsePkce = true;
        openIdConnectOptions.SaveTokens = false;
        openIdConnectOptions.GetClaimsFromUserInfoEndpoint = false;
        openIdConnectOptions.MapInboundClaims = false;
        openIdConnectOptions.ClaimActions.Remove("iss");
        openIdConnectOptions.Scope.Clear();
        openIdConnectOptions.Scope.Add("openid");
        openIdConnectOptions.Scope.Add("profile");
        openIdConnectOptions.Prompt = "select_account";
        openIdConnectOptions.SignInScheme = IdentitySessionDefaults.Scheme;
        openIdConnectOptions.TokenValidationParameters.IssuerValidator = EntraIssuerValidator.Validate;
        openIdConnectOptions.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
        openIdConnectOptions.NonceCookie.SecurePolicy = CookieSecurePolicy.Always;
        openIdConnectOptions.Events.OnRedirectToIdentityProvider = redirectContext =>
        {
          redirectContext.ProtocolMessage.Prompt = "select_account";
          ApplyPublicRedirectUri(redirectContext.HttpContext, redirectContext.ProtocolMessage);
          return Task.CompletedTask;
        };
        openIdConnectOptions.Events.OnAuthorizationCodeReceived = authorizationCodeReceivedContext =>
        {
          ApplyPublicRedirectUri(authorizationCodeReceivedContext.HttpContext, authorizationCodeReceivedContext.TokenEndpointRequest);
          return Task.CompletedTask;
        };
        openIdConnectOptions.Events.OnTokenValidated = tokenValidatedContext =>
        {
          CopyIssuerClaimIfMissing(tokenValidatedContext.Principal, tokenValidatedContext.SecurityToken);
          return Task.CompletedTask;
        };
        openIdConnectOptions.Events.OnTicketReceived = async ticketReceivedContext =>
        {
          ticketReceivedContext.HandleResponse();
          await EntraTicketHttp.HandleTicketAsync(
            ticketReceivedContext.HttpContext,
            ticketReceivedContext.Principal,
            ticketReceivedContext.Properties,
            ticketReceivedContext.HttpContext.RequestAborted);
        };
      });
  }

  private static void CopyIssuerClaimIfMissing(ClaimsPrincipal? claimsPrincipal, SecurityToken? securityToken)
  {
    if (claimsPrincipal is null || securityToken is null)
    {
      return;
    }

    if (claimsPrincipal.FindFirst("iss") is not null)
    {
      return;
    }

    string? issuer = securityToken.Issuer;
    if (string.IsNullOrWhiteSpace(issuer))
    {
      return;
    }

    if (claimsPrincipal.Identity is not ClaimsIdentity claimsIdentity)
    {
      return;
    }

    claimsIdentity.AddClaim(new Claim("iss", issuer));
  }

  private static void ApplyPublicRedirectUri(HttpContext httpContext, OpenIdConnectMessage? openIdConnectMessage)
  {
    if (openIdConnectMessage is null)
    {
      return;
    }

    EntraAuthenticationOptions entraAuthenticationOptions = httpContext.RequestServices
      .GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value;
    if (entraAuthenticationOptions.TryGetPublicRedirectUri(out string? redirectUri))
    {
      openIdConnectMessage.RedirectUri = redirectUri;
    }
  }
}
