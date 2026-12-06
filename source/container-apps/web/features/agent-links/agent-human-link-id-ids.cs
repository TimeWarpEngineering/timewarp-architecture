#region Purpose
// Stable identity for an optional Agent ↔ Human link (never required for paid service).
#endregion

#region Design
// [TypedId] generates the house BCL surface so call sites cannot mix this Guid with ProfileId
// or PrincipalId. Empty remains unguardable for default(T) — use IsEmpty at edges.
// One id per concept: this file compiles into web-ids, which web-domain and web-contracts both
// reference, so the link root, the link contracts and routes ({AgentHumanLinkId:AgentHumanLinkId}), the
// handlers and the SPA all use this type. On the wire it is the Guid string. The namespace is the
// slice's, so Features.AgentLinks.Domain code sees it without a using.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

[TypedId]
public readonly partial record struct AgentHumanLinkId;
