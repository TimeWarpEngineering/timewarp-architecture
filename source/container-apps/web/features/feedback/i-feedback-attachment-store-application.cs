#region Purpose
// Application port for feedback attachment rows. Handlers never take a DbContext.
#endregion

#region Design
// Same shape as IFeedbackStore: EfFeedbackAttachmentStore, registered by PostgresDbModule when
// it sees a connection string (no in-memory store since task 522). Blob bytes are a
// separate port so a row and its object can fail independently.
// TryLink is a conditional write: it succeeds only for the owner's still-unlinked row, so
// two submits or a submit racing a remove cannot both claim one file. UnlinkAll is the
// compensation when a filing cannot link everything; it works by item id, so a link that
// committed but then threw is undone too. RemoveExpiredUnlinked deletes rows one
// at a time under the same unlinked condition and returns only the rows it deleted, so the
// caller deletes exactly those blobs.
// TryLinkAsync: Links the attachment to the item when it exists, is owned by ownerPrincipalId, and
// is still unlinked. False otherwise.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

public interface IFeedbackAttachmentStore
{
  Task AddAsync(FeedbackAttachment feedbackAttachment, CancellationToken cancellationToken = default);

  Task<FeedbackAttachment?> FindAsync(
    FeedbackAttachmentId feedbackAttachmentId,
    CancellationToken cancellationToken = default);

  Task<IReadOnlyList<FeedbackAttachment>> ListByItemAsync(
    FeedbackItemId feedbackItemId,
    CancellationToken cancellationToken = default);

  Task<int> CountUnlinkedByOwnerAsync(
    PrincipalId ownerPrincipalId,
    CancellationToken cancellationToken = default);

  Task<bool> TryLinkAsync(
    FeedbackAttachmentId feedbackAttachmentId,
    PrincipalId ownerPrincipalId,
    FeedbackItemId feedbackItemId,
    CancellationToken cancellationToken = default);

  Task UnlinkAllAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default);

  Task<IReadOnlyList<FeedbackAttachment>> RemoveExpiredUnlinkedAsync(
    PrincipalId ownerPrincipalId,
    DateTimeOffset uploadedBefore,
    CancellationToken cancellationToken = default);

  Task RemoveAsync(FeedbackAttachmentId feedbackAttachmentId, CancellationToken cancellationToken = default);
}
