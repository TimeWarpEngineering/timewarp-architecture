#region Purpose
// Bound Authentication:Entra section: OIDC authority and home tenant, client registration, public callback origin.
#endregion

#region Design
// RFC 219 D10 config sketch. Section name is Authentication:Entra (not the type name) so the bind
// is explicit in Program — do not rely on AddFluentValidatedOptions' type-name default.
// This section is wiring and secrets only. Policy (offered, bootstrap, accepted tenants) is the
// site settings row, and nothing here is copied into it.
// Microsoft 365 is wired when ClientId is non-empty (IsWired). That one test registers the named
// entra scheme, makes the validator require the rest of the section, and gates the login offer.
// IsWiredIn reads the raw section because scheme registration runs before options bind.
// identity-session stays DefaultScheme.
// TenantId supplies the initial OIDC authority segment (a tenant GUID, organizations, or common). A GUID is
// also the home tenant (HomeTenantId), which tenant acceptance always accepts in Restricted mode;
// organizations and common retain a home only when RegistrationHomeTenantId is supplied. AllowBootstrap, ReseedSiteSettings, and
// TrustedTenants are not properties: the validator fails boot when configuration still carries
// them.
// PublicOrigin is the browser-facing origin when Web.Server sits behind a proxy that forwards
// over http (YARP http://_http.web-server, ACA ingress). Unset keeps request-derived redirect_uri
// (direct https://localhost:63611). Do not default from Ingress:PublicUrl — that is a dashboard
// display URL and can differ from the origin in use (63610 vs shared host). Do not consume
// X-Forwarded-* here: since task 070-008 the ingress sends the destination as Host, so a
// request-derived redirect_uri behind YARP names web-server, not the browser origin — PublicOrigin
// is required for any proxied Entra deployment. X-Forwarded-Host is read only by
// HttpRequestHostAccessor for passkey RP-ID selection, where it can only select an approved RP ID.
// TenantDisplayName / TenantDomain are informational (boot/status display from `dev entra setup`);
// they are not used for OIDC authority and stay optional with no validator rules.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public sealed class EntraAuthenticationOptions
{
  public const string SectionKey = "Authentication:Entra";

  public string Instance { get; set; } = "https://login.microsoftonline.com/";
  public string TenantId { get; set; } = null!;
  public string? TenantDisplayName { get; set; }
  public string? TenantDomain { get; set; }
  public string ClientId { get; set; } = null!;
  public string? ClientSecret { get; set; }
  public string CallbackPath { get; set; } = "/signin-oidc";

  public string? PublicOrigin { get; set; }

  public bool IsWired => !string.IsNullOrWhiteSpace(ClientId);
  public bool DirectorySyncConfigured => IsWired && HomeTenantId.HasValue && !string.IsNullOrWhiteSpace(ClientSecret);

  [ExternalId("Microsoft Entra mints the tenant id.")]
  public Guid? RegistrationHomeTenantId { get; set; }

  [ExternalId("Microsoft Entra mints the tenant id.")]
  public Guid? HomeTenantId => ParseHomeTenantId(TenantId) ?? RegistrationHomeTenantId;

  public bool RegistrationConfirmed(SiteSettings? siteSettings) =>
    IsWired && string.Equals(ClientId, siteSettings?.ConfirmedWorkAccountClient, StringComparison.OrdinalIgnoreCase);

  public bool UseOrganizations(SiteSettings? siteSettings) =>
    ParseHomeTenantId(TenantId) is { } home && siteSettings is not null && RegistrationConfirmed(siteSettings)
    && EntraTenantIds.NeedsWorkAccounts(siteSettings.EntraTenantAcceptanceMode, siteSettings.EntraAcceptedTenants, home);

  public static bool IsWiredIn(IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(configuration);
    return !string.IsNullOrWhiteSpace(configuration[$"{SectionKey}:{nameof(ClientId)}"]);
  }

  public static Guid? ParseHomeTenantId(string? tenantId) =>
    Guid.TryParse(tenantId?.Trim(), out Guid parsedTenantId) && parsedTenantId != Guid.Empty
      ? parsedTenantId
      : null;

  [SuppressMessage(
    "Design",
    "CA1054:URI-like parameters should not be strings",
    Justification = "OpenIdConnectMessage.RedirectUri is a string; PublicOrigin is concatenated with CallbackPath as that protocol value.")]
  public bool TryGetPublicRedirectUri([NotNullWhen(true)] out string? redirectUri)
  {
    redirectUri = null;
    if (string.IsNullOrWhiteSpace(PublicOrigin))
    {
      return false;
    }

    string origin = PublicOrigin.Trim().TrimEnd('/');
    string callback = string.IsNullOrWhiteSpace(CallbackPath) ? "/signin-oidc" : CallbackPath.Trim();
    if (!callback.StartsWith('/', StringComparison.Ordinal))
    {
      callback = "/" + callback;
    }

    redirectUri = origin + callback;
    return true;
  }
}
