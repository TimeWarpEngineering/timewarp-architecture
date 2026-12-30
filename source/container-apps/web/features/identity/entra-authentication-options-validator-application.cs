#region Purpose
// Startup-time FluentValidation guard for Authentication:Entra and for authentication keys that were removed.
#endregion

#region Design
// When ClientId is empty Microsoft 365 is not wired and the rest of the section may be
// placeholders — do not fail boot. When ClientId is set, require Instance, TenantId, and
// CallbackPath so AddOpenIdConnect is not registered with a blank authority. ClientSecret is not
// required here (user secrets / Key Vault). organizations / common / a tenant GUID are all valid
// TenantId strings: they select the initial OIDC authority, and a GUID is also the home tenant.
// Removed keys fail boot with a message that names the key and what replaces it, so a deployment
// whose configuration still carries one stops at startup instead of being silently ignored:
// Authentication:Entra:TrustedTenants, Authentication:Entra:AllowBootstrap,
// Authentication:Entra:ReseedSiteSettings, and the whole SignInOptions section. A key counts as
// present when configuration has it or anything under it, including an empty JSON array or object
// (a key with a null value). These checks need IConfiguration; the parameterless constructor skips
// them.
// PublicOrigin is optional (empty = request-derived redirect_uri). When set it must be an absolute
// https URI, or http only for a loopback host (TimeWarp.Identity's LoopbackHost, shared with the
// WebAuthn origin fallback) — never a non-https public host, and never a path/query
// (it is an origin, not the full redirect URI). Validated even when ClientId is empty so a bad
// value cannot sit dormant until Microsoft 365 is wired.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public sealed class EntraAuthenticationOptionsValidator : AbstractValidator<EntraAuthenticationOptions>
{
  public const string TrustedTenantsRemovedMessage =
    "Authentication:Entra:TrustedTenants was removed. Tenant acceptance is the policy on /Admin/Authentication; a GUID Authentication:Entra:TenantId is always accepted.";

  public const string AllowBootstrapRemovedMessage =
    "Authentication:Entra:AllowBootstrap was removed. Bootstrap is off until an administrator turns it on at /Admin/Authentication. Delete the key.";

  public const string ReseedSiteSettingsRemovedMessage =
    "Authentication:Entra:ReseedSiteSettings was removed. Nothing is copied from configuration into site settings; edit policy at /Admin/Authentication. Delete the key.";

  public const string SignInOptionsRemovedMessage =
    "SignInOptions was removed. Passkey is always available, and Microsoft 365 is wired by Authentication:Entra:ClientId and switched off at /Admin/Authentication. Delete the section.";

  private static readonly (string Key, string Message)[] RemovedKeys =
  [
    ($"{EntraAuthenticationOptions.SectionKey}:TrustedTenants", TrustedTenantsRemovedMessage),
    ($"{EntraAuthenticationOptions.SectionKey}:AllowBootstrap", AllowBootstrapRemovedMessage),
    ($"{EntraAuthenticationOptions.SectionKey}:ReseedSiteSettings", ReseedSiteSettingsRemovedMessage),
    ("SignInOptions", SignInOptionsRemovedMessage),
  ];

  public EntraAuthenticationOptionsValidator()
    : this(configuration: null)
  {
  }

  public EntraAuthenticationOptionsValidator(IConfiguration? configuration)
  {
    if (configuration is not null)
    {
      foreach ((string key, string message) in RemovedKeys)
      {
        RuleFor(entraAuthenticationOptions => entraAuthenticationOptions)
          .Must(_ => !HasKey(configuration, key))
          .WithMessage(message);
      }
    }

    When
    (
      entraAuthenticationOptions => entraAuthenticationOptions.IsWired,
      () =>
      {
        RuleFor(entraAuthenticationOptions => entraAuthenticationOptions.Instance).NotEmpty();
        RuleFor(entraAuthenticationOptions => entraAuthenticationOptions.TenantId).NotEmpty();
        RuleFor(entraAuthenticationOptions => entraAuthenticationOptions.RegistrationHomeTenantId)
          .Must((entraAuthenticationOptions, home) => home is null || (home != Guid.Empty &&
            (home == EntraAuthenticationOptions.ParseHomeTenantId(entraAuthenticationOptions.TenantId)
              || string.Equals(entraAuthenticationOptions.TenantId?.Trim(), "organizations", StringComparison.OrdinalIgnoreCase)
              || string.Equals(entraAuthenticationOptions.TenantId?.Trim(), "common", StringComparison.OrdinalIgnoreCase))))
          .WithMessage("RegistrationHomeTenantId must be a non-empty tenant GUID matching the single-tenant authority or paired with organizations or common.");
        RuleFor(entraAuthenticationOptions => entraAuthenticationOptions.CallbackPath).NotEmpty();
      }
    );

    RuleFor(entraAuthenticationOptions => entraAuthenticationOptions.PublicOrigin)
      .Must(BeValidPublicOrigin)
      .When(entraAuthenticationOptions => !string.IsNullOrWhiteSpace(entraAuthenticationOptions.PublicOrigin))
      .WithMessage("Authentication:Entra:PublicOrigin must be an absolute https URI (http is allowed only for localhost).");
  }

  internal static bool HasKey(IConfiguration configuration, string key)
  {
    foreach (KeyValuePair<string, string?> keyValuePair in configuration.AsEnumerable())
    {
      if (string.Equals(keyValuePair.Key, key, StringComparison.OrdinalIgnoreCase)
        || keyValuePair.Key.StartsWith(key + ":", StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }
    }

    return false;
  }

  private static bool BeValidPublicOrigin(string? value)
  {
    if (string.IsNullOrWhiteSpace(value))
    {
      return true;
    }

    if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out Uri? uri))
    {
      return false;
    }

    if (!string.IsNullOrEmpty(uri.UserInfo)
      || !string.IsNullOrEmpty(uri.Query)
      || !string.IsNullOrEmpty(uri.Fragment))
    {
      return false;
    }

    if (uri.AbsolutePath is not ("/" or ""))
    {
      return false;
    }

    if (uri.Scheme == Uri.UriSchemeHttps)
    {
      return true;
    }

    return uri.Scheme == Uri.UriSchemeHttp && LoopbackHost.IsLoopback(uri.Host);
  }
}

public sealed class EntraAuthenticationOptionsStartupValidator : IValidateOptions<EntraAuthenticationOptions>
{
  private readonly IConfiguration Configuration;

  public EntraAuthenticationOptionsStartupValidator(IConfiguration configuration)
  {
    Configuration = configuration;
  }

  public ValidateOptionsResult Validate(string? name, EntraAuthenticationOptions options)
  {
    FluentValidation.Results.ValidationResult validationResult =
      new EntraAuthenticationOptionsValidator(Configuration).Validate(options);
    if (validationResult.IsValid)
    {
      return ValidateOptionsResult.Success;
    }

    return ValidateOptionsResult.Fail(validationResult.Errors.Select(static validationFailure => validationFailure.ErrorMessage));
  }
}
