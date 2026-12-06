#region Purpose
// Site-settings choice of who may hold and use a passkey on this site.
#endregion

#region Design
// Anyone is the zero value so a JSON body or database row that omits the field stays Anyone,
// the template default. ExistingAccounts stops passkey account creation; a signed-in person may
// still add one and existing passkeys still sign in. AdministratorsOnly lets only an
// administrator add a passkey or sign in with one. A passkey sign-in skips what Microsoft 365
// enforces (conditional access, Entra's own multi-factor rules, a disabled account), so a staff
// site keeps passkeys for the administrator's way in when Microsoft 365 sign-in is broken.
// Who counts as an administrator is the web host's decision; PasskeyAudienceRules takes it as a
// flag. Undefined values are rejected, same as PasskeyPromptMode.
// The OpenAPI schema description is the Description attribute.
#endregion

namespace TimeWarp.Identity;

[System.ComponentModel.Description("Who may hold and use a passkey: anyone, existing accounts only, or administrators only.")]
public enum PasskeyAudience
{
  Anyone = 0,

  ExistingAccounts = 1,

  AdministratorsOnly = 2
}
