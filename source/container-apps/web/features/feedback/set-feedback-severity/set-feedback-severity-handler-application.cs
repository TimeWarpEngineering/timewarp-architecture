#region Purpose
// Sets a feedback item's review severity and records it in the thread. Sends no email.
#endregion

#region Design
// The author is the authenticated caller (ICurrentPrincipalAccessor), never the client.
// Unset and undefined severities are 400; the current severity is 409 (the aggregate refuses
// both, and the handler answers first so the client gets a problem, not an exception). Status
// is left alone. There is no mail sender: a review is not a status call. A concurrent writer
// is 409 Changed.
// Task 409: principal is the subject (whose item and authority); a linked agent acting for that
// principal is recorded on the entry as the acting agent (CurrentCaller.ActingAgentPrincipalId).
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using static TimeWarp.Architecture.Features.Feedback.SetFeedbackSeverity;
using DomainSeverity = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackSeverity;

public sealed class SetFeedbackSeverity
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
      CurrentCaller? currentCaller = await CurrentPrincipalAccessor
        .GetCurrentCallerAsync(cancellationToken)
        .ConfigureAwait(false);
      PrincipalId? principalId = currentCaller?.SubjectPrincipalId;
      if (principalId is null)
      {
        return FeedbackProblems.Unauthenticated();
      }

      if (FeedbackContractMap.ToDomain(request.FeedbackSeverity) is not { } feedbackSeverity || feedbackSeverity == DomainSeverity.Unset)
      {
        return FeedbackProblems.InvalidSeverity();
      }

      FeedbackItem? feedbackItem = await FeedbackStore
        .FindAsync(request.FeedbackItemId, cancellationToken)
        .ConfigureAwait(false);
      if (feedbackItem is null)
      {
        return FeedbackProblems.NotFound();
      }

      if (!feedbackItem.CanSetSeverityTo(feedbackSeverity))
      {
        return FeedbackProblems.SeverityUnchanged(feedbackSeverity.ToString());
      }

      feedbackItem.SetSeverity(feedbackSeverity, principalId.Value, DateTimeOffset.UtcNow, currentCaller?.ActingAgentPrincipalId);
      if (!await FeedbackStore.UpdateAsync(feedbackItem, cancellationToken).ConfigureAwait(false))
      {
        return FeedbackProblems.Changed();
      }

      return new Response(
        itemFeedbackAdminView: await FeedbackContractMap
          .AdminViewAsync(feedbackItem, FeedbackAttachmentStore, FeedbackAttachmentBlobStore, ProfileEmailLookup, FeedbackOwnerNames, cancellationToken)
          .ConfigureAwait(false));
    }
  }
}
