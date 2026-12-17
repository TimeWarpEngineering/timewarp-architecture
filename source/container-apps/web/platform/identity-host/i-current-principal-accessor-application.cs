#region Purpose
// Port for reading the current request's caller principal id regardless of which authentication
// scheme authenticated it — the scheme-agnostic counterpart to IBrowserSessionService (cookie-only)
// and IAgentCallerContext (agent-token-only), for surfaces a caller can reach via EITHER scheme.
#endregion

#region Design
// Task 104-005 / 182-006: the credential surface (list/add/revoke) accepts either the
// identity-session cookie OR an agent bearer token (PermissionIds.CredentialManageSelf + dual
// AuthenticationSchemes on contracts; agents need scope credential:manage expanded by the
// evaluator). Handlers resolve "whose credentials" from whichever scheme authenticated the
// request, without branching on cookie-vs-bearer themselves.
// Why not reuse IBrowserSessionService.GetCurrentPrincipalIdAsync or IAgentCallerContext.
// GetCurrentCaller: both are deliberately SINGLE-scheme ports (the former calls
// HttpContext.AuthenticateAsync against the identity-session scheme by name; the latter checks
// AuthenticationType == agent-token before trusting the claims) — correct for their own
// single-scheme endpoints, but neither can serve a policy that accepts either scheme without the
// caller trying one, catching the miss, and trying the other. This port instead reads
// HttpContext.User directly.
// Merged identities (task 409 replaces the round-1 M1 reasoning). When the combined policy lists
// several schemes, ASP.NET Core authenticates every listed scheme the request carries credentials
// for and merges each successful identity onto HttpContext.User. The earlier version of this
// region read the first principal-id claim and argued that either identity was a principal the
// caller controls. That stopped holding once a token can carry another principal as its subject:
// a delegated bearer (agent A for human H) beside a cookie for H2 would act on whichever came
// first. RequestCallerResolver now reads each authenticated identity on its own and returns a
// caller only when every identity agrees on (subject, actor, delegation); any disagreement is no
// caller (null here: 401 in handlers, unmet requirement in PermissionRequirementHandler). The
// ordinary single-identity request is unchanged.
// Subject and actor (task 409). GetCurrentPrincipalIdAsync returns the SUBJECT: whose data and
// authority the request uses. Every existing call site means "whose data", so they keep calling
// it. GetCurrentCallerAsync returns both; code that records who did something (feedback activity
// actor) reads ActorPrincipalId. On a cookie or an ordinary agent token the two are equal; on a
// delegated agent token the actor is the agent and the subject is the human it acts for.
// GetCurrentCallerAsync has a default body (subject = actor from GetCurrentPrincipalIdAsync) so
// host-free test fakes that only model one principal need no change; HttpCurrentPrincipalAccessor
// overrides it with the resolved pair.
// Both schemes write the caller's principal id under the SAME claim type
// (IdentitySessionDefaults.PrincipalIdClaimType — AgentTokenDefaults' own Design region documents
// that this is a deliberate shared claim type, not a coincidence), which is what makes one
// implementation correct for both schemes.
// Async signature (Task<PrincipalId?>) matches IBrowserSessionService for call-site consistency
// (handlers already `await` a caller-resolution port) even though the web-server implementation
// performs no I/O — a synchronous claim read wrapped in Task.FromResult, mirroring
// IAgentCallerContext's reasoning for why ITS synchronous signature needs no awaiting (the claims
// are already sitting on HttpContext.User), just expressed as async for uniformity with the other
// port instead of adding a third, sync-only shape to the abstraction set.
// Returns null (never throws) when there is no authenticated caller or the claim is missing/
// unparsable — callers treat this as a defense-in-depth 401 even though the policy's
// RequireAuthenticatedUser() should make the null case unreachable in practice (same posture as
// IAgentCallerContext's Design region).
#endregion

namespace TimeWarp.Architecture.Abstractions;

public interface ICurrentPrincipalAccessor
{
  Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken);

  async Task<CurrentCaller?> GetCurrentCallerAsync(CancellationToken cancellationToken)
  {
    PrincipalId? principalId = await GetCurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
    return principalId is { } subjectPrincipalId
      ? new CurrentCaller(subjectPrincipalId, subjectPrincipalId, DelegationId: null)
      : null;
  }
}

public sealed record CurrentCaller(PrincipalId SubjectPrincipalId, PrincipalId ActorPrincipalId, DelegationId? DelegationId)
{
  public bool IsDelegated => DelegationId is not null;

  public PrincipalId? ActingAgentPrincipalId => IsDelegated ? ActorPrincipalId : null;
}
