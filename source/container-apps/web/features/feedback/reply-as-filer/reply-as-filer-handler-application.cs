#region Purpose
// Adds the filer's answer to the thread of one of their own feedback items.
#endregion

#region Design
// Owner comes from ICurrentPrincipalAccessor. Another principal's item and a missing id are the
// same 404, matching GetFeedback. No mail: administrators read the thread in the admin view.
// The response is the filer-visible thread (FeedbackContractMap.FilerThread).
// Task 409: principal is the subject (whose item and authority); a linked agent acting for that
// principal is recorded on the entry as the acting agent (CurrentCaller.ActingAgentPrincipalId).
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using static TimeWarp.Architecture.Features.Feedback.ReplyAsFiler;

public sealed class ReplyAsFiler
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IFeedbackStore FeedbackStore;

    public Handler(ICurrentPrincipalAccessor currentPrincipalAccessor, IFeedbackStore feedbackStore)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      FeedbackStore = feedbackStore;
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

      if (!FeedbackProblems.IsValidMessage(request.Body))
      {
        return FeedbackProblems.InvalidMessage();
      }

      FeedbackItem? feedbackItem = await FeedbackStore
        .FindAsync(request.FeedbackItemId, cancellationToken)
        .ConfigureAwait(false);
      if (feedbackItem is null || feedbackItem.OwnerPrincipalId != principalId.Value)
      {
        return FeedbackProblems.NotFound();
      }

      feedbackItem.AddFilerReply(principalId.Value, request.Body, DateTimeOffset.UtcNow, currentCaller?.ActingAgentPrincipalId);
      if (!await FeedbackStore.UpdateAsync(feedbackItem, cancellationToken).ConfigureAwait(false))
      {
        return FeedbackProblems.Changed();
      }

      return new Response(
        feedbackItemId: feedbackItem.Id,
        feedbackStatus: FeedbackContractMap.ToContract(feedbackItem.FeedbackStatus),
        activity: FeedbackContractMap.FilerThread(feedbackItem));
    }
  }
}
