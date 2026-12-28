#region Purpose
// Shared bindable shape for GetSiteSettings / UpdateSiteSettings (Entra policy and passkey prompt).
#endregion

#region Design
// I*Details so the Settings Authentication section binds one shape. Version is not on this
// interface — it is the concurrency token on Command/Response, not a form field the user types.
// UpdateSiteSettings.Command implements the generated CopyBeyondDetails hook to copy Version.
// PasskeyPromptMode and EntraTenantAcceptanceMode use TimeWarp.Identity enums
// (JsonStringEnumConverter). Validator: both enums must be defined. Accepted tenants call
// EntraTenantIds.TryNormalize, the same check SiteSettings uses, so an empty Guid, a bad
// domain, the distinct-count cap, and duplicate collapse cannot drift. An empty list is valid
// and means Restricted accepts nobody. Null is refused. Task 306: this shape is the trust
// policy. Task 401: each entry is a tenant id plus an optional domain.
// AssistantName is not on this shape. UpdateAssistantName owns the name so an authentication
// save does not round-trip it. AiByokMode is not on this shape either. UpdateAiByokMode owns
// the mode so an authentication save cannot overwrite it. GetSiteSettings.Response implements
// IAssistantNameDetails and IAiByokModeDetails so those commands copy from the whole response.
// UpdateSiteSettings.Response still echoes the stored name and the stored mode.
// PasskeyAudience is on this shape (task 561, replacing task 553's AllowNewPasskeyAccounts). Its
// zero value is Anyone, so a writer that omits the field leaves passkeys open. The validator
// requires a defined value. Whether AdministratorsOnly may be saved depends on configuration, so
// UpdateSiteSettings.Handler checks that, not this validator.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

public interface ISiteSettingsDetails
{
  [Description("Whether Microsoft 365 sign-in is offered.")]
  bool EntraSignInEnabled { get; set; }
  [Description("Whether a Microsoft 365 sign-in may create the first account.")]
  bool EntraAllowBootstrap { get; set; }
  [Description("When users are prompted to add a passkey.")]
  PasskeyPromptMode PasskeyPromptMode { get; set; }
  [Description("Which Entra tenants may sign in.")]
  EntraTenantAcceptanceMode EntraTenantAcceptanceMode { get; set; }
  [Description("Tenants accepted when the acceptance mode is Restricted.")]
  List<EntraAcceptedTenant> EntraAcceptedTenants { get; set; }
  [Description("Who may hold and use a passkey: Anyone, ExistingAccounts, or AdministratorsOnly.")]
  PasskeyAudience PasskeyAudience { get; set; }
}

public sealed class SiteSettingsDetailsValidator : AbstractValidator<ISiteSettingsDetails>
{
  public SiteSettingsDetailsValidator()
  {
    RuleFor(siteSettingsDetails => siteSettingsDetails.PasskeyPromptMode)
      .IsInEnum();
    RuleFor(siteSettingsDetails => siteSettingsDetails.EntraTenantAcceptanceMode)
      .IsInEnum();
    RuleFor(siteSettingsDetails => siteSettingsDetails.PasskeyAudience)
      .IsInEnum();
    RuleFor(siteSettingsDetails => siteSettingsDetails.EntraAcceptedTenants)
      .NotNull()
      .WithMessage("Accepted tenant ids are required.");
    RuleFor(siteSettingsDetails => siteSettingsDetails.EntraAcceptedTenants)
      .Custom(static (ids, validationContext) =>
      {
        if (ids is null)
        {
          return;
        }

        if (!EntraTenantIds.TryNormalize(ids, out _, out string? error))
        {
          validationContext.AddFailure(error ?? "Accepted tenant ids are invalid.");
        }
      });
  }
}

public static class SiteAuthenticationPolicy
{
  public static AuthenticationPolicy EvaluatePolicy(this ISiteSettingsDetails siteSettingsDetails, bool wired, bool hasHome)
  {
    ArgumentNullException.ThrowIfNull(siteSettingsDetails);
    return AuthenticationPolicy.Evaluate(wired, hasHome, siteSettingsDetails.EntraSignInEnabled,
      siteSettingsDetails.EntraAllowBootstrap, siteSettingsDetails.EntraTenantAcceptanceMode,
      siteSettingsDetails.EntraAcceptedTenants.Count > 0, siteSettingsDetails.PasskeyAudience);
  }
}
