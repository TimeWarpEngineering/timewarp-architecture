#region Purpose
// Port that records DPoP jti values so a proof cannot be replayed.
#endregion

#region Design
// TryAccept is one-shot: the first call with a jti records it until expiresAt; a second call
// with the same jti returns false even if the first request failed later in the handler.
// The store does not interpret the proof — DPoPProof.Validate computes expiresAt from iat
// plus the proof lifetime. Process-local like IAgentTokenStore; a multi-instance host needs
// a shared implementation behind this same shape.
#endregion

namespace TimeWarp.Identity;

public interface IDpopReplayStore
{
  bool TryAccept(string jti, DateTimeOffset expiresAt);
}
