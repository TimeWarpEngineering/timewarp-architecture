#region Purpose
// Adds an admin-only internal note to a feedback item.
#endregion

#region Design
// The author is the authenticated administrator. No mail: the filer never learns a note
// exists. A concurrent writer is 409 Changed.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using static TimeWarp.Architecture.Features.Feedback.AddFeedbackNote;

public sealed class AddFeedbackNote
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IFeedbackStore FeedbackStore;
    private readonly IFeedbackAttachmentStore FeedbackAttachmentStore;
    private readonly IFeedbackAttachmentBlobStore FeedbackAttachmentBlobStore;
    private readonly IProfileEmailLookup ProfileEmailLookup;
    private readonly FeedbackOwnerNames FeedbackOwnerNames;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IFeedbackStore feedbackStore,
      IFeedbackAttachmentStore feedbackAttachmentStore,
      IFeedbackAttachmentBlobStore feedbackAttachmentBlobStore,
      IProfileEmailLookup profileEmailLookup,
      FeedbackOwnerNames feedbackOwnerNames)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      FeedbackStore = feedbackStore;
      FeedbackAttachmentStore = feedbackAttachmentStore;
      FeedbackAttachmentBlobStore = feedbackAttachmentBlobStore;
      ProfileEmailLookup = profileEmailLookup;
      FeedbackOwnerNames = feedbackOwnerNames;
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

      if (!FeedbackProblems.IsValidMessage(request.Body))
      {
        return FeedbackProblems.InvalidMessage();
      }

      FeedbackItem? feedbackItem = await FeedbackStore
        .FindAsync(FeedbackItemId.From(request.FeedbackItemId), cancellationToken)
        .ConfigureAwait(false);
      if (feedbackItem is null)
      {
        return FeedbackProblems.NotFound();
      }

      feedbackItem.AddInternalNote(principalId.Value.Value, request.Body, DateTimeOffset.UtcNow);
      if (!await FeedbackStore.UpdateAsync(feedbackItem, cancellationToken).ConfigureAwait(false))
      {
        return FeedbackProblems.Changed();
      }

      return new Response(
        itemFeedbackAdminView: await FeedbackContractMap.AdminViewAsync(feedbackItem, FeedbackAttachmentStore, FeedbackAttachmentBlobStore, ProfileEmailLookup, FeedbackOwnerNames, cancellationToken)
          .ConfigureAwait(false));
    }
  }
}
