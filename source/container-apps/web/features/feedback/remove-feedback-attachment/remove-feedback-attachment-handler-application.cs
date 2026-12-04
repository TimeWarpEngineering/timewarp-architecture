#region Purpose
// Deletes an unlinked attachment owned by the caller, row and blob.
#endregion

#region Design
// Filed attachments are part of the item, so Link makes remove a 409. Another principal
// and a missing id are the same 404. The row is removed first; the blob delete follows
// so a failed blob delete cannot leave a row pointing at nothing the caller can still see.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using static TimeWarp.Architecture.Features.Feedback.RemoveFeedbackAttachment;

public sealed class RemoveFeedbackAttachment
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IFeedbackAttachmentStore FeedbackAttachmentStore;
    private readonly IFeedbackAttachmentBlobStore FeedbackAttachmentBlobStore;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IFeedbackAttachmentStore feedbackAttachmentStore,
      IFeedbackAttachmentBlobStore feedbackAttachmentBlobStore)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      FeedbackAttachmentStore = feedbackAttachmentStore;
      FeedbackAttachmentBlobStore = feedbackAttachmentBlobStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Command request,
      CancellationToken cancellationToken)
    {
      PrincipalId? principalId = await CurrentPrincipalAccessor
        .GetCurrentPrincipalIdAsync(cancellationToken)
        .ConfigureAwait(false);
      if (principalId is null)
      {
        return FeedbackProblems.Unauthenticated();
      }

      FeedbackAttachment? feedbackAttachment = await FeedbackAttachmentStore
        .FindAsync(FeedbackAttachmentId.From(request.AttachmentId), cancellationToken)
        .ConfigureAwait(false);
      if (feedbackAttachment is null || feedbackAttachment.OwnerPrincipalId != principalId.Value.Value)
      {
        return FeedbackProblems.NotFound();
      }

      if (feedbackAttachment.FeedbackItemId is not null)
      {
        return FeedbackProblems.AlreadyFiled();
      }

      string storageKey = feedbackAttachment.StorageKey;
      await FeedbackAttachmentStore.RemoveAsync(feedbackAttachment.Id, cancellationToken).ConfigureAwait(false);
      await FeedbackAttachmentBlobStore.DeleteAsync(storageKey, cancellationToken).ConfigureAwait(false);
      return new Response(attachmentId: feedbackAttachment.Id.Value);
    }
  }
}
