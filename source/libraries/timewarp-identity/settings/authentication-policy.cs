#region Purpose
// Evaluate sign-in settings against deployment capabilities for editors, agents, setup and saves.
#endregion

#region Design
// Only effective values contribute to access. A hidden setting stays in the draft and in storage.
// A saved administrators-only choice must remain explainable even after deployment wiring disappears.
#endregion

namespace TimeWarp.Identity;

public sealed record AuthenticationPolicy
{
  public bool CanOffer { get; private init; }
  public bool Offered { get; private init; }
  public bool OfferOff => CanOffer && !Offered;
  public bool ShowAccountCreation => Offered;
  public bool ShowOrganizationMode => Offered;
  public bool ShowReminder => Offered;
  public bool ShowList => Offered && !AnyOrganization;
  public bool AnyOrganization { get; private init; }
  public bool AllowsBootstrap { get; private init; }
  public bool OpenPasskeys { get; private init; }
  public bool NoOrganization { get; private init; }
  public bool AcceptsOrganizations => Offered && !NoOrganization;
  public bool AnyoneCanJoin => AnyOrganization && AllowsBootstrap;
  public bool NobodyCanJoin => !OpenPasskeys && !(AcceptsOrganizations && AllowsBootstrap);
  public bool ShowAdministratorsOnly => Offered || Problem is not null;
  public string? AdministratorsOnlyReason { get; private init; }
  public string? Problem { get; private init; }

  public bool Allows(PasskeyAudience passkeyAudience) =>
    passkeyAudience != PasskeyAudience.AdministratorsOnly || AdministratorsOnlyReason is null;

  public static AuthenticationPolicy Evaluate(
    bool wired, bool hasHome, bool enabled, bool bootstrap, EntraTenantAcceptanceMode entraTenantAcceptanceMode,
    bool hasListedOrganization, PasskeyAudience passkeyAudience)
  {
    bool offered = wired && enabled;
    bool any = offered && entraTenantAcceptanceMode == EntraTenantAcceptanceMode.Any;
    bool none = offered && !any && !hasHome && !hasListedOrganization;
    string? reason = !offered
      ? "Administrators only requires Microsoft 365 sign-in. Turn it on or choose another passkey option."
      : none
        ? "Administrators only requires at least one organization that can sign in with Microsoft 365."
        : null;
    return new AuthenticationPolicy
    {
      CanOffer = wired,
      Offered = offered,
      AnyOrganization = any,
      AllowsBootstrap = offered && bootstrap,
      OpenPasskeys = PasskeyAudienceRules.AllowsNewAccount(passkeyAudience),
      NoOrganization = none,
      AdministratorsOnlyReason = reason,
      Problem = passkeyAudience == PasskeyAudience.AdministratorsOnly ? reason : null
    };
  }
}
