#region Purpose
// Server-side credential rules shared by the handlers that enforce them and the read that reports availability.
#endregion

#region Design
// Revoke and GetCredentials share the last-active guard. Link availability follows EntraSignInOffer.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

public static class CredentialRules
{
  public static bool CanRevoke(int activeCredentialCount) =>
    activeCredentialCount > 1;
}
