#region Purpose
// Port for "may this agent act for this human right now, and with what grant?" so identity and
// authorization can check a delegation without referencing the agent-links slice.
#endregion

#region Design
// Task 409. The agent-links slice owns the grant (it is stored on the link) and implements this
// port; token issuance (identity slice), the agent-token authentication handler, and
// PermissionRequirementHandler consume it (TWA0009: platform port, slice implementation).
// FindActiveAsync is the issuance lookup by (actor, subject). GetActiveAsync is the per-request
// lookup by the delegation id the token carries. Both return null unless the link is approved
// and carries an unexpired grant (AgentHumanLink.IsDelegationActive), so a revoke, a cleared
// grant, or an expiry is seen on the next call. Neither caches.
// RecordUseAsync stamps the link's last delegated use for the human's link page. It writes at
// most once per UseStampInterval per link (it compares against the LastUsedAt it just read), so
// the bearer hot path stays read-mostly. Advisory: it never throws for a lost race.
// AgentDelegation.DelegationId carries the link id's Guid; platform code does not see slice types.
#endregion

namespace TimeWarp.Architecture.Authorization;

public sealed record AgentDelegation(
  DelegationId DelegationId,
  PrincipalId ActorPrincipalId,
  PrincipalId SubjectPrincipalId,
  bool AllPermissions,
  IReadOnlyList<string> GrantedPermissionIds,
  DateTimeOffset? ExpiresAt,
  DateTimeOffset? LastUsedAt);

public interface IAgentDelegationSource
{
  Task<AgentDelegation?> FindActiveAsync(
    PrincipalId actorPrincipalId,
    PrincipalId subjectPrincipalId,
    CancellationToken cancellationToken = default);

  Task<AgentDelegation?> GetActiveAsync(DelegationId delegationId, CancellationToken cancellationToken = default);

  Task RecordUseAsync(AgentDelegation agentDelegation, CancellationToken cancellationToken = default);
}
