#region Purpose
// Shared refusal for creating a new account with a passkey when the site setting is off.
#endregion

#region Design
// StartPasskeyRegistration calls this only for ForCurrentAccount false. CompletePasskeyRegistration
// always creates a new account, so it always calls this, including a ceremony that started while
// the setting was on. The check runs before a challenge is issued or consumed. A missing row
// allows registration: the default is true, and the first administrator is created that way.
// ForCurrentAccount true, passkey sign-in, and add-existing-passkey do not call this.
// PasskeySignInMethodGateBehavior still refuses every passkey ceremony when Passkey is not
// listed. That behavior runs first, so either refusal is enough when both apply.
// Turning the setting off needs a signed-in administrator, who already has an account, so this
// check cannot lock the site out. No extra lockout guard.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

using TimeWarp.Identity;

public static class PasskeyRegistrationPolicy
{
  public static async ValueTask<SharedProblemDetails?> ClosedProblemAsync(
    ISiteSettingsStore siteSettingsStore,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(siteSettingsStore);
    SiteSettings? settings = await siteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
    if (settings?.AllowNewPasskeyAccounts != false)
    {
      return null;
    }

    return IdentityProblems.PasskeyRegistrationClosed();
  }
}
