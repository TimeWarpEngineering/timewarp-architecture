#region Purpose
// The "acting for" half of a delegated agent token: whose authority the agent uses and which
// host-side delegation record allowed it.
#endregion

#region Design
// Task 409: delegation, not impersonation. The token's PrincipalId stays the agent (the actor);
// SubjectPrincipalId is the human the agent acts for. DelegationId is an opaque host id (the
// agent-human link id on web-server); this library never interprets it. The store only carries
// both values from Issue to Validate. Whether the delegation is still live (link approved, grant
// present and unexpired) is a host check on every request, the same split as principal liveness
// (see IAgentTokenStore's Design region).
#endregion

namespace TimeWarp.Identity;

public sealed record AgentTokenDelegation(PrincipalId SubjectPrincipalId, DelegationId DelegationId);
