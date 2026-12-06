#region Purpose
// RFC 219 D8: detect Entra-without-passkey from the GetCredentials Type list for the add-passkey soft prompt.
#endregion

#region Design
// Visibility is a Type-list predicate, not a TrustTier and not quarantine. An active EntraAccount
// without an active Passkey → show. Dismissed (session / later) → hide. Null snapshot (not
// fetched) → hide so the banner never flashes before GetCredentials returns. AgentKey does not
// count as a passkey. Callers render or hide UI only — this type never authorizes or redirects.
// canAddPasskey is GetCredentials CanAddPasskey (task 561). False (a non-administrator under
// PasskeyAudience AdministratorsOnly) → hide, so neither the soft banner nor the Required gate
// asks for a passkey the server would refuse to add.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

using static GetCredentials;

public static class PasskeySoftPrompt
{
  public const string LaterStorageKey = "twe-passkey-soft-prompt-later";

  public static bool ShouldShow(IReadOnlyList<CredentialSummary>? credentials, bool dismissed, bool canAddPasskey)
  {
    if (dismissed || !canAddPasskey || credentials is null)
    {
      return false;
    }

    bool hasActiveEntra = false;
    bool hasActivePasskey = false;
    foreach (CredentialSummary credentialSummary in credentials)
    {
      if (!credentialSummary.IsActive)
      {
        continue;
      }

      if (credentialSummary.CredentialType == CredentialType.EntraAccount)
      {
        hasActiveEntra = true;
      }
      else if (credentialSummary.CredentialType == CredentialType.Passkey)
      {
        hasActivePasskey = true;
      }
    }

    return hasActiveEntra && !hasActivePasskey;
  }
}
