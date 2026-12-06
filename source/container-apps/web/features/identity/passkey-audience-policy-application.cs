#region Purpose
// Server enforcement of the PasskeyAudience site setting on the passkey ceremonies.
#endregion

#region Design
// One refusal per path, each read from PasskeyAudienceRules:
//   - NewAccountProblemAsync: StartPasskeyRegistration (ForCurrentAccount false) and
//     CompletePasskeyRegistration, which always creates an account and so also refuses a ceremony
//     that started under Anyone. Runs before a challenge is issued or consumed. 403 Registration
//     closed (task 553's problem) for every audience but Anyone.
//   - AddPasskeyProblemAsync: StartPasskeyRegistration (ForCurrentAccount true), AddPasskey, and
//     both add-existing-passkey endpoints. 403 PasskeyAdministratorsOnly for a non-administrator
//     under AdministratorsOnly.
//   - SignInProblemAsync: CompletePasskeyAuthentication, called only after the assertion is
//     verified so the answer says nothing about an account to someone who cannot prove a passkey.
//     403 telling the person to sign in with Microsoft 365.
// A missing settings row reads as Anyone: the default, and the first administrator is created
// that way. The audience is read only when it can refuse, so the administrator check (a role
// expansion) runs only under AdministratorsOnly.
// Administrator is PermissionIds.AdminAccess, the Admin nav audience lock every admin page sits
// behind, evaluated on the identity-session scheme so it is the principal's role grant whatever
// scheme carried the request (an agent token never adds a human role). Bootstrap administrators
// count. Nothing here revokes a passkey: losing the role refuses sign-in, regaining it allows it.
// PasskeySignInMethodGateBehavior still refuses every passkey ceremony when Passkey is not listed.
// That behavior runs first, so either refusal is enough when both apply.
// IsAdministratorAsync: GetCredentials uses it for CanAddPasskey, so the Settings page, the
// add-passkey prompt, and the Required gate show only what these refusals allow.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public static class PasskeyAudiencePolicy
{
  public static async ValueTask<PasskeyAudience> ReadAsync(
    ISiteSettingsStore siteSettingsStore,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(siteSettingsStore);
    SiteSettings? siteSettings = await siteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
    return siteSettings?.PasskeyAudience ?? PasskeyAudience.Anyone;
  }

  public static Task<bool> IsAdministratorAsync(
    IPermissionEvaluator permissionEvaluator,
    PrincipalId principalId,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(permissionEvaluator);
    return permissionEvaluator.HasPermissionAsync(
      principalId,
      AuthenticationSchemeNames.IdentitySession,
      PermissionIds.AdminAccess,
      cancellationToken);
  }

  public static async ValueTask<bool> AllowsAddPasskeyAsync(
    ISiteSettingsStore siteSettingsStore,
    IPermissionEvaluator permissionEvaluator,
    PrincipalId principalId,
    CancellationToken cancellationToken)
  {
    PasskeyAudience passkeyAudience = await ReadAsync(siteSettingsStore, cancellationToken).ConfigureAwait(false);
    if (PasskeyAudienceRules.AllowsAddPasskey(passkeyAudience, isAdministrator: false))
    {
      return true;
    }

    bool isAdministrator = await IsAdministratorAsync(permissionEvaluator, principalId, cancellationToken).ConfigureAwait(false);
    return PasskeyAudienceRules.AllowsAddPasskey(passkeyAudience, isAdministrator);
  }

  public static async ValueTask<SharedProblemDetails?> NewAccountProblemAsync(
    ISiteSettingsStore siteSettingsStore,
    CancellationToken cancellationToken)
  {
    PasskeyAudience passkeyAudience = await ReadAsync(siteSettingsStore, cancellationToken).ConfigureAwait(false);
    return PasskeyAudienceRules.AllowsNewAccount(passkeyAudience)
      ? null
      : IdentityProblems.PasskeyRegistrationClosed();
  }

  public static async ValueTask<SharedProblemDetails?> AddPasskeyProblemAsync(
    ISiteSettingsStore siteSettingsStore,
    IPermissionEvaluator permissionEvaluator,
    PrincipalId principalId,
    CancellationToken cancellationToken)
  {
    bool allowed = await AllowsAddPasskeyAsync(siteSettingsStore, permissionEvaluator, principalId, cancellationToken)
      .ConfigureAwait(false);
    return allowed ? null : IdentityProblems.PasskeyAdministratorsOnly();
  }

  public static async ValueTask<SharedProblemDetails?> SignInProblemAsync(
    ISiteSettingsStore siteSettingsStore,
    IPermissionEvaluator permissionEvaluator,
    PrincipalId principalId,
    CancellationToken cancellationToken)
  {
    PasskeyAudience passkeyAudience = await ReadAsync(siteSettingsStore, cancellationToken).ConfigureAwait(false);
    if (PasskeyAudienceRules.AllowsSignIn(passkeyAudience, isAdministrator: false))
    {
      return null;
    }

    bool isAdministrator = await IsAdministratorAsync(permissionEvaluator, principalId, cancellationToken).ConfigureAwait(false);
    return PasskeyAudienceRules.AllowsSignIn(passkeyAudience, isAdministrator)
      ? null
      : IdentityProblems.PasskeySignInAdministratorsOnly();
  }
}
