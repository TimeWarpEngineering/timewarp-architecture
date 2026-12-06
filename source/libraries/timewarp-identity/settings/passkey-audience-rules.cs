#region Purpose
// The one reading of PasskeyAudience: which passkey actions a caller may take.
#endregion

#region Design
// Server handlers enforce these and the server-owned availability flags (GetCredentials
// CanAddPasskey) are computed from them, so the client shows what the server will accept.
// The administrator flag comes from the caller; this type does not decide who is one.
// A stored passkey is never removed by the audience. A person who loses the administrator role
// keeps the passkey and AllowsSignIn turns false; regaining the role turns it true again.
// AllowsNewAccount: Creating an account with a passkey. Only Anyone.
// AllowsAddPasskey: Adding a passkey to the signed-in account (create or add existing).
// AllowsSignIn: Signing in with a stored passkey.
// The add-passkey prompt and the Required gate apply only where AllowsAddPasskey holds.
// CanSave: AdministratorsOnly needs Microsoft 365 sign-in offered, or everyone who is not an
// administrator has no way to sign in. The settings save refuses it and the admin page disables
// the choice from the same predicate.
#endregion

namespace TimeWarp.Identity;

public static class PasskeyAudienceRules
{
  public static bool AllowsNewAccount(PasskeyAudience passkeyAudience) =>
    passkeyAudience == PasskeyAudience.Anyone;

  public static bool AllowsAddPasskey(PasskeyAudience passkeyAudience, bool isAdministrator) =>
    passkeyAudience != PasskeyAudience.AdministratorsOnly || isAdministrator;

  public static bool AllowsSignIn(PasskeyAudience passkeyAudience, bool isAdministrator) =>
    passkeyAudience != PasskeyAudience.AdministratorsOnly || isAdministrator;

  public static bool CanSave(PasskeyAudience passkeyAudience, bool microsoft365Offered) =>
    passkeyAudience != PasskeyAudience.AdministratorsOnly || microsoft365Offered;
}
