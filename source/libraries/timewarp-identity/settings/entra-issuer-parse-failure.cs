#region Purpose
// Why an OpenID issuer string is not an Entra v2 tenant issuer.
#endregion

#region Design
// Distinct from EntraTenantLookupOutcome. The lookup can fail before an issuer exists
// (network, timeout, HTTP status). This enum is only the issuer-string check.
#endregion

namespace TimeWarp.Identity;

public enum EntraIssuerParseFailure
{
  None = 0,

  Missing,

  Malformed,

  NotAGuid,

  WrongHost,
}
