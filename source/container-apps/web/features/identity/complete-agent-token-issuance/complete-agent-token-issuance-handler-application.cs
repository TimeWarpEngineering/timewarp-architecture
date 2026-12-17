#region Purpose
// Server-side handler for the CompleteAgentTokenIssuance command: verifies the agent's proof of
// possession for a previously-registered key and mints a scoped bearer access token on success.
#endregion

#region Design
// Order is deliberate and replay-safety-critical: decode -> consume the challenge -> validate scope
// shape (null/empty guard, then canonicalize, then check for unknown scopes) -> look up the
// credential/principal -> verify -> quarantine check -> issue. Consuming the challenge BEFORE
// verification means a tampered/replayed payload can never retry the same challenge, even when the
// request fails for an unrelated reason (e.g. an unknown scope) later in the same handler call.
// Single-consumer ladder — problems only extracted to IdentityProblems; no ceremony helper (task
// 131-002: token issuance not shared with a second handler).
// Null-Scopes defense-in-depth: the contract Validator rejects a null or empty Scopes list
// before this handler runs. This handler's own check covers a direct mediator Send that
// bypasses FluentValidationBehavior.
// Scope canonicalization: duplicate entries are removed with StringComparer.Ordinal immediately
// after the null guard, before the unknown-scope check, the store Issue call, and the Response.
// A caller that sends the same scope twice gets a token, claims, and response that agree on one
// entry. The local scopes variable, not command.Scopes, is the canonical form used downstream.
// Scope validation (unknown scope -> 400 invalid_scope) runs BEFORE the credential lookup: this is a
// REQUEST-shape check — scope names are public constants (AgentScopes), so echoing unrecognized
// names discloses nothing about any principal/credential.
// No-enumeration-oracle posture: an unknown KeyId, a revoked credential, a missing principal, and a
// bad signature all return the SAME generic 400 "Token issuance failed."
// Quarantine is checked only after AgentKeyProof.Verify succeeds, and that check returns 403.
// Checking after Verify means the caller has proved possession before the distinguishable 403
// is reachable, as in CompletePasskeyAuthentication.
// Approved scopes (task 466) are checked after that same proof and the active-principal check,
// and before the last-used stamp and Issue. The approved set is identity:read plus the
// principal's effective-role agent scopes plus grants on the principal. A request that names
// anything else returns 403 unapproved_scope listing only the missing scopes and issues no
// token. The challenge is already consumed. Unknown scope strings stay the earlier 400.
// At bearer VALIDATION time (not issuance), quarantine is a SILENT Fail -> 401 — see
// AgentTokenAuthenticationHandler's Design region. The two are deliberately different.
// Last-used (task 248-002): after Verify AND the quarantine check pass, the handler stamps the
// agent key's Credential.LastUsedAt via CredentialUsageRecorder.RecordAsync — issuance is
// per-ceremony, so it writes every time. This is the handler's ONLY Update* call (the 104-028
// "zero Update* calls" note is superseded). Advisory: a lost version race against a concurrent
// RevokeCredential is dropped by the recorder, never retried, never fails issuance. The issued
// grant carries credential.Id so the per-request bearer validator can coalesce its own stamps.
// Issue always stores the RFC 7638 JWK thumbprint of the proving key. Binding is required
// on every agent token; there is no unbound issuance path.
// Delegation (task 409): when ActForPrincipalId is set, after the scope check the handler asks
// IAgentDelegationSource for a live delegation from this agent to that principal (approved link,
// unexpired grant). None is 403 unapproved_delegation, like unapproved_scope, and no token. The
// lifetime is the smaller of TokenLifetimeMinutes and the time left on the grant, so an issued
// token cannot outlive the grant; the per-request check still ends it sooner on a revoke.
#endregion

namespace TimeWarp.Architecture.Features.Identity.Application;

using static TimeWarp.Architecture.Features.Identity.CompleteAgentTokenIssuance;

public sealed partial class CompleteAgentTokenIssuance
{
  public class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IPrincipalStore PrincipalStore;
    private readonly IAgentKeyChallengeStore AgentKeyChallengeStore;
    private readonly IAgentTokenStore AgentTokenStore;
    private readonly IOptions<AgentTokenOptions> Options;
    private readonly CredentialUsageRecorder CredentialUsageRecorder;
    private readonly IAgentScopeApproval ScopeApprovalAgentScopeApproval;
    private readonly IAgentDelegationSource AgentDelegationSource;
    private readonly TimeProvider TimeProvider;

    public Handler
    (
      IPrincipalStore principalStore,
      IAgentKeyChallengeStore agentKeyChallengeStore,
      IAgentTokenStore agentTokenStore,
      IOptions<AgentTokenOptions> options,
      CredentialUsageRecorder credentialUsageRecorder,
      IAgentScopeApproval agentScopeApproval,
      IAgentDelegationSource agentDelegationSource,
      TimeProvider timeProvider
    )
    {
      PrincipalStore = principalStore;
      AgentKeyChallengeStore = agentKeyChallengeStore;
      AgentTokenStore = agentTokenStore;
      Options = options;
      CredentialUsageRecorder = credentialUsageRecorder;
      ScopeApprovalAgentScopeApproval = agentScopeApproval;
      AgentDelegationSource = agentDelegationSource;
      TimeProvider = timeProvider;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Command command, CancellationToken cancellationToken)
    {
      if (!WebAuthnPayloadDecoder.TryDecode(command.KeyId, out byte[] keyId)
        || !WebAuthnPayloadDecoder.TryDecode(command.Challenge, out byte[] challengeBytes)
        || !WebAuthnPayloadDecoder.TryDecode(command.Signature, out byte[] signatureBytes))
      {
        return IdentityProblems.MalformedPayload("KeyId, Challenge, and Signature");
      }

      if (!AgentKeyChallengeStore.TryConsume(AgentKeyCeremonyType.TokenIssuance, challengeBytes))
      {
        return IdentityProblems.ChallengeInvalid("token issuance");
      }

      if (command.Scopes is null || command.Scopes.Count == 0)
      {
        return IdentityProblems.InvalidScope([]);
      }

      var scopes = command.Scopes.Distinct(StringComparer.Ordinal).ToList();

      var unknownScopes = scopes.Where(scope => !AgentScopes.IsKnown(scope)).ToList();
      if (unknownScopes.Count > 0)
      {
        return IdentityProblems.InvalidScope(unknownScopes);
      }

      Credential? credential = await PrincipalStore.FindCredentialByHandleAsync(CredentialType.AgentKey, keyId, cancellationToken);
      if (credential?.IsRevoked != false)
      {
        return IdentityProblems.IssuanceFailed();
      }

      Principal? principal = await PrincipalStore.GetPrincipalAsync(credential.PrincipalId, cancellationToken);
      if (principal is null)
      {
        return IdentityProblems.IssuanceFailed();
      }

      AgentKeyProofResult verifyAgentKeyProofResult =
        AgentKeyProof.Verify(AgentKeyCeremonyType.TokenIssuance, credential.PublicMaterial, challengeBytes, signatureBytes);
      if (!verifyAgentKeyProofResult.IsValid)
      {
        return IdentityProblems.IssuanceFailed();
      }

      if (!principal.IsActive)
      {
        return IdentityProblems.Quarantined();
      }

      AgentScopeApprovalSnapshot agentScopeApprovalSnapshot = await ScopeApprovalAgentScopeApproval.GetSnapshotAsync(principal.Id, cancellationToken);
      var unapproved = scopes.Where(scope => !agentScopeApprovalSnapshot.IsApproved(scope)).ToList();
      if (unapproved.Count > 0)
      {
        return IdentityProblems.UnapprovedScope(unapproved);
      }

      AgentDelegation? agentDelegation = null;
      if (command.ActForPrincipalId is { } actForPrincipalId)
      {
        agentDelegation = await AgentDelegationSource.FindActiveAsync(principal.Id, actForPrincipalId, cancellationToken);
        if (agentDelegation is null)
        {
          return IdentityProblems.UnapprovedDelegation();
        }
      }

      await CredentialUsageRecorder.RecordAsync(PrincipalStore, credential, cancellationToken);

      if (!EcP256Jwk.TryFromSpki(credential.PublicMaterial, out EcP256Jwk? ecP256Jwk))
      {
        return IdentityProblems.IssuanceFailed();
      }

      AgentTokenOptions agentTokenOptions = Options.Value;
      var lifetime = TimeSpan.FromMinutes(agentTokenOptions.TokenLifetimeMinutes);
      AgentTokenDelegation? agentTokenDelegation = null;
      if (agentDelegation is not null)
      {
        if (agentDelegation.ExpiresAt is { } grantExpiresAt)
        {
          TimeSpan remaining = grantExpiresAt - TimeProvider.GetUtcNow();
          if (remaining < TimeSpan.FromSeconds(1))
          {
            return IdentityProblems.UnapprovedDelegation();
          }

          if (remaining < lifetime)
          {
            lifetime = TimeSpan.FromSeconds(Math.Floor(remaining.TotalSeconds));
          }
        }

        agentTokenDelegation = new AgentTokenDelegation(agentDelegation.SubjectPrincipalId, agentDelegation.DelegationId);
      }

      string accessToken = AgentTokenStore.Issue(principal.Id, credential.Id, scopes, lifetime, ecP256Jwk.Thumbprint, agentTokenDelegation);

      return new Response(accessToken, (int)lifetime.TotalSeconds, scopes, principal.Id, agentTokenDelegation?.SubjectPrincipalId);
    }
  }
}
