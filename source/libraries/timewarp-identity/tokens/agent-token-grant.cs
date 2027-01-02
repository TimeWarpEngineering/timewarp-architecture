#region Purpose
// A validated agent access token's claims: who it belongs to, which credential minted it, what it authorizes, and when it stops.
#endregion

#region Design
// Record, not a class with a private ctor + factory (unlike WebAuthnRegistrationResult/
// AgentKeyProofResult): a grant has no invalid-state to guard against — any (PrincipalId,
// non-null Scopes, ExpiresAt) combination is a legitimate value the store can return, so there is no
// invariant a private constructor would be protecting. IAgentTokenStore.Validate returns this or
// null uniformly (see that port's Design region) — never an exception, never a distinguishable
// "expired" vs "unknown token" result.
// CredentialId: the agent key that proved possession at issuance, carried so the
// per-request bearer validator can stamp Credential.LastUsedAt (coalesced —
// CredentialUsageRecorder). It is NOT a claim on the ticket and is never re-verified at
// validation time; revoking the key does not invalidate already-issued tokens (unchanged
// posture — tokens are short-lived and re-issuance requires a fresh proof).
// ConfirmationThumbprint is the RFC 7638 JWK thumbprint of that same key (DPoP jkt).
// Every issued token is bound; a request must present a DPoP proof whose jwk hashes to
// this value. The store does not verify the proof — the authentication handler does.
// AgentTokenDelegation (task 409) is null on an ordinary token. When set, the token is the agent
// acting for AgentTokenDelegation.SubjectPrincipalId; PrincipalId is still the agent.
#endregion

namespace TimeWarp.Identity;

public sealed record AgentTokenGrant(
  PrincipalId PrincipalId,
  CredentialId CredentialId,
  IReadOnlyList<string> Scopes,
  DateTimeOffset ExpiresAt,
  string ConfirmationThumbprint,
  AgentTokenDelegation? AgentTokenDelegation = null)
{
  public OrganizationId? OrganizationId { get; init; }
}
