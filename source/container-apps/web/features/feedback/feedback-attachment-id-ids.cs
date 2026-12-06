#region Purpose
// Stable identity of one feedback attachment.
#endregion

#region Design
// [TypedId] generates the house Guid surface so an attachment id cannot be passed where a
// FeedbackItemId is required. Empty remains unguardable for default(T).
// One id per concept: this file compiles into web-ids, which web-domain and web-contracts both
// reference, so the attachment entity, the attachment contracts and routes
// ({FeedbackAttachmentId:FeedbackAttachmentId}), the handlers and the SPA all use this type. On the wire
// it is the Guid string. The namespace is the slice's, so Features.Feedback.Domain code sees it
// without a using.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

[TypedId]
public readonly partial record struct FeedbackAttachmentId;
