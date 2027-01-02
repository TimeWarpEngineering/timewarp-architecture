#region Purpose
// Returns one feedback item to its owner.
#endregion

#region Design
// A missing id and an id owned by another principal are both 404. The response kind is mapped
// back by name onto the contract enum. Attachments are the rows linked to this item, each with
// IsFilePresent from the byte store (task 522). Status and
// the thread are the filer's view (FeedbackContractMap.FilerThread: no internal notes).
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using static TimeWarp.Architecture.Features.Feedback.GetFeedback;

public sealed class GetFeedback
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IFeedbackStore FeedbackStore;
    private readonly IFeedbackAttachmentStore FeedbackAttachmentStore;
    private readonly IBlobStore BlobStore;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IFeedbackStore feedbackStore,
      IFeedbackAttachmentStore feedbackAttachmentStore,
      [FromKeyedServices(FeedbackAttachmentContent.Slice)] IBlobStore blobStore)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      FeedbackStore = feedbackStore;
      FeedbackAttachmentStore = feedbackAttachmentStore;
      BlobStore = blobStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
      CancellationToken cancellationToken)
    {
      PrincipalId? principalId = await CurrentPrincipalAccessor
        .GetCurrentPrincipalIdAsync(cancellationToken)
        .ConfigureAwait(false);
      if (principalId is null)
      {
        return FeedbackProblems.Unauthenticated();
      }

      FeedbackItem? feedbackItem = await FeedbackStore
        .FindAsync(request.FeedbackItemId, cancellationToken)
        .ConfigureAwait(false);
      if (feedbackItem is null || feedbackItem.OwnerPrincipalId != principalId.Value)
      {
        return FeedbackProblems.NotFound();
      }

      List<Attachment> attachments = await FeedbackContractMap
        .AttachmentsAsync(FeedbackAttachmentStore, BlobStore, feedbackItem.Id, cancellationToken)
        .ConfigureAwait(false);

      return new Response(
        feedbackItemId: feedbackItem.Id,
        permalink: FeedbackPermalink.For(feedbackItem.Id),
        feedbackKind: FeedbackContractMap.ToContract(feedbackItem.FeedbackKind),
        title: feedbackItem.Title,
        body: feedbackItem.Body,
        filedAt: feedbackItem.FiledAt,
        attachments: attachments,
        feedbackStatus: FeedbackContractMap.ToContract(feedbackItem.FeedbackStatus),
        activity: FeedbackContractMap.FilerThread(feedbackItem));
    }
  }
}
