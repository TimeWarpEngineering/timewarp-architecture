#region Purpose
// SPA state for signing in: session presence, Microsoft 365 availability, and the passkey / Microsoft 365 ceremonies' outcomes.
#endregion

#region Design
// Every sign-in interaction on Login, Choose Microsoft 365 and the Passkeys demo is an ActionSet
// here, so the action catalog, State telemetry and headless tests see the same seam the buttons use.
// Pages dispatch and read; handlers own the ceremony (PasskeyCeremonyClient), the BFF calls, the
// Entra challenge navigation (forceLoad) and the post-sign-in navigation.
// ReturnPath on an action is re-collapsed by LoginPage.GetSafeReturnUrl inside the handler: an
// action can be dispatched by something other than the page (palette, agent, test), so the
// open-redirect guard sits where the navigation happens. StayOnPage ("") on the passkey actions
// means "stay here" (Passkeys demo) and publishes a success outcome instead of navigating.
// Outcomes go to NotificationState via OutcomeNotification / ProblemDetailsNotification (TWA0025).
// CeremonyFailed is the page-facing flag, set false at the start of each ceremony so callers can
// sequence follow-up actions only after a success.
// Microsoft365ChoiceValid: null = not checked yet, false = the parked Entra sign-in expired (load
// said so, or a completion problem mentioned "expired").
// OfferedMethods: null until a read succeeds. An empty list is a completed read that offers
// nothing. OfferedMethodsFailed is true only after a completed failure, so the login card can
// say so. A failure leaves the list null, and the required-passkey gate stays off.
// Microsoft365Offered and PasskeyOffered derive from that list.
// PasskeyAudience starts Anyone and is replaced by a successful read. The login card hides
// create-account unless it is Anyone and, under AdministratorsOnly, shows a small administrator
// sign-in link in place of the passkey button. A failed read does not clear it, because the card
// paints no buttons while the list is null.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

[StateAccess]
public sealed partial class SignInState : State<SignInState>
{
  public const string StayOnPage = "";

  public bool? IsAuthenticated { get; private set; }

  private List<SignInMethod>? OfferedMethodList { get; set; }

  public IReadOnlyList<SignInMethod>? OfferedMethods => OfferedMethodList;

  public bool? Microsoft365Offered =>
    OfferedMethodList is null ? null : OfferedMethodList.Contains(SignInMethod.Microsoft365);

  public bool? PasskeyOffered =>
    OfferedMethodList is null ? null : OfferedMethodList.Contains(SignInMethod.Passkey);

  public bool DirectorySyncAvailable { get; private set; }

  public bool IsRouteAvailable(string route) =>
    DirectorySyncAvailable || !string.Equals(route, MicrosoftAdministration.DirectoryRoute, StringComparison.OrdinalIgnoreCase);

  public bool OfferedMethodsFailed { get; private set; }

  public PasskeyAudience PasskeyAudience { get; private set; }

  public bool? Microsoft365ChoiceValid { get; private set; }

  public bool CeremonyFailed { get; private set; }

  public CredentialId? LastRegisteredCredentialId { get; private set; }

  public string? LastRegisteredProviderLabel { get; private set; }

  public override void Initialize()
  {
    IsAuthenticated = null;
    OfferedMethodList = null;
    DirectorySyncAvailable = false;
    OfferedMethodsFailed = false;
    PasskeyAudience = PasskeyAudience.Anyone;
    Microsoft365ChoiceValid = null;
    CeremonyFailed = false;
    LastRegisteredCredentialId = null;
    LastRegisteredProviderLabel = null;
  }
}
