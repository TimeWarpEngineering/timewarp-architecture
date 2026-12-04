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
    private readonly IFeedbackAttachmentBlobStore FeedbackAttachmentBlobStore;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IFeedbackStore feedbackStore,
      IFeedbackAttachmentStore feedbackAttachmentStore,
      IFeedbackAttachmentBlobStore feedbackAttachmentBlobStore)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      FeedbackStore = feedbackStore;
      FeedbackAttachmentStore = feedbackAttachmentStore;
      FeedbackAttachmentBlobStore = feedbackAttachmentBlobStore;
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
        .FindAsync(FeedbackItemId.From(request.FeedbackItemId), cancellationToken)
        .ConfigureAwait(false);
      if (feedbackItem is null || feedbackItem.OwnerPrincipalId != principalId.Value.Value)
      {
        return FeedbackProblems.NotFound();
      }

      List<Attachment> attachments = await FeedbackContractMap
        .AttachmentsAsync(FeedbackAttachmentStore, FeedbackAttachmentBlobStore, feedbackItem.Id, cancellationToken)
        .ConfigureAwait(false);

      return new Response(
        feedbackItemId: feedbackItem.Id.Value,
        permalink: FeedbackPermalink.For(feedbackItem.Id.Value),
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
