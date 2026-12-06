#region Purpose
// Stable identity of one filed feedback item.
#endregion

#region Design
// [TypedId] generates the house Guid surface (Value/New/From, fail-closed JSON) so a feedback
// id cannot be passed where a ProfileId or another aggregate id is required.
// One id per concept: this file compiles into web-ids, which web-domain and web-contracts both
// reference, so the FeedbackItem root, the feedback contracts, list items and routes
// ({FeedbackItemId:FeedbackItemId}), the handlers and the SPA all use this type. On the wire it is
// the Guid string. The namespace is the slice's, so Features.Feedback.Domain code sees it without
// a using.
// Empty remains unguardable for default(T) — callers use IsEmpty at the edge.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[TypedId]
public readonly partial record struct FeedbackItemId;
