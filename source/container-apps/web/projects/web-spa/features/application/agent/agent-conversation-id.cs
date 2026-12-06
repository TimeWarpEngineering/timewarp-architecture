#region Purpose
// Identity of one Ask conversation's scoped credential.
#endregion

#region Design
// AgentConversationCredentialIssuer mints it when a conversation starts, and AgentSurfaceState
// keeps it with the principal that minted it. [TypedId] keeps it out of a PrincipalId or any
// other Guid slot. It lives only in the browser and never reaches the wire.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[TypedId]
public readonly partial record struct AgentConversationId;
