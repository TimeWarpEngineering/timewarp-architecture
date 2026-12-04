#region Purpose
// Registers Entra as a named OpenID Connect scheme under identity-session default; never DefaultScheme.
#endregion

#region Design
// RFC 219 D10: AddOpenIdConnect("entra") with cookieScheme left to the existing identity-session
// cookie. Do not call AddMicrosoftIdentityWebAppAuthentication — that helper steals DefaultScheme.
// OnTicketReceived always HandleResponse, then EntraTicketHttp (attach/bootstrap/sync-hit +
// SignIn identity-session + redirect). prompt=select_account on both Options.Prompt and the
// redirect-to-IdP event. MapInboundClaims=false so tid/oid/iss keep JWT names.
// IssuerValidator is always EntraIssuerValidator (organizations/common/consumers metadata issuer is
// a {tenantid} placeholder; single-tenant GUID authorities use the same tid pin). ValidateIssuer
// stays true — do not disable it. TenantId selects that authority only. Which tids may sign in
// is SiteSettings (restricted list or any tenant), evaluated after this issuer pin. A GUID
// authority still completes OIDC only for that tenant; organizations or common is required
// before another tenant's ticket can reach the policy.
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
  public static void AddNamedEntraScheme(AuthenticationBuilder authenticationBuilder, IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(authenticationBuilder);
    ArgumentNullException.ThrowIfNull(configuration);

    authenticationBuilder.Services.AddHostedService<EntraSchemeRegistrationLogHostedService>();
    authenticationBuilder.AddOpenIdConnect
    (
      EntraLinkDefaults.Scheme,
      options =>
      {
        EntraAuthenticationOptions entraAuthenticationOptions = new();
        configuration.GetSection(EntraAuthenticationOptions.SectionKey).Bind(entraAuthenticationOptions);

        string instance = string.IsNullOrWhiteSpace(entraAuthenticationOptions.Instance)
          ? "https://login.microsoftonline.com/"
          : entraAuthenticationOptions.Instance.TrimEnd('/');
        string tenant = string.IsNullOrWhiteSpace(entraAuthenticationOptions.TenantId) ? "organizations" : entraAuthenticationOptions.TenantId.Trim();

        options.Authority = $"{instance}/{tenant}/v2.0";
        options.ClientId = entraAuthenticationOptions.ClientId;
        options.ClientSecret = entraAuthenticationOptions.ClientSecret;
        options.CallbackPath = string.IsNullOrWhiteSpace(entraAuthenticationOptions.CallbackPath) ? "/signin-oidc" : entraAuthenticationOptions.CallbackPath;
        options.ResponseType = "code";
        options.UsePkce = true;
        options.SaveTokens = false;
        options.GetClaimsFromUserInfoEndpoint = false;
        options.MapInboundClaims = false;
        options.ClaimActions.Remove("iss");
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Prompt = "select_account";
        options.SignInScheme = IdentitySessionDefaults.Scheme;
        options.TokenValidationParameters.IssuerValidator = EntraIssuerValidator.Validate;
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
        options.NonceCookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Events.OnRedirectToIdentityProvider = context =>
        {
          context.ProtocolMessage.Prompt = "select_account";
          ApplyPublicRedirectUri(context.HttpContext, context.ProtocolMessage);
          return Task.CompletedTask;
        };
        options.Events.OnAuthorizationCodeReceived = context =>
        {
          ApplyPublicRedirectUri(context.HttpContext, context.TokenEndpointRequest);
          return Task.CompletedTask;
        };
        options.Events.OnTokenValidated = context =>
        {
          CopyIssuerClaimIfMissing(context.Principal, context.SecurityToken);
          return Task.CompletedTask;
        };
        options.Events.OnTicketReceived = async context =>
        {
          context.HandleResponse();
          await EntraTicketHttp.HandleTicketAsync(
            context.HttpContext,
            context.Principal,
            context.Properties,
            context.HttpContext.RequestAborted);
        };
      }
    );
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
