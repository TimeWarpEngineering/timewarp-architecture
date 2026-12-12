#region Purpose
// Distinguishes why a DPoP proof was rejected so the authentication handler can challenge uniformly.
#endregion

#region Design
// One 401 surface for every failure: missing header, malformed JWT, bad signature, wrong key,
// stale iat, replayed jti, method/URL mismatch, or ath mismatch. The reason is for tests and
// logs, not for the WWW-Authenticate error code (always invalid_dpop_proof).
#endregion

namespace TimeWarp.Identity;

public enum DPoPProofFailureReason
{
  None = 0,
  Missing,
  Malformed,
  InvalidSignature,
  ConfirmationMismatch,
  MethodMismatch,
  UriMismatch,
  Stale,
  Replay,
  AccessTokenHashMismatch,
}
