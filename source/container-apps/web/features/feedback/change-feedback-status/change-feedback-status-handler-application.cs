#region Purpose
// Moves a feedback item to another status, records it in the thread, and emails the filer when
// the new status is one the filer is told about.
#endregion

#region Design
// The author is the authenticated administrator (ICurrentPrincipalAccessor), never the client.
// New and undefined statuses are 400; the current status is 409 (the aggregate refuses both,
// and the handler answers first so the client gets a problem, not an exception). Store write
// before mail. A concurrent writer is 409 Changed. Mail only when
// FeedbackStatusRules.NotifiesFiler(status) — UnderReview / InProgress churn stays in-app.
// Task 409: principal is the subject (whose item and authority); a linked agent acting for that
// principal is recorded on the entry as the acting agent (CurrentCaller.ActingAgentPrincipalId).
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using static TimeWarp.Architecture.Features.Feedback.ChangeFeedbackStatus;
using DomainStatus = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackStatus;

public sealed class ChangeFeedbackStatus
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IFeedbackStore FeedbackStore;
    private readonly IFeedbackAttachmentStore FeedbackAttachmentStore;
    private readonly IFeedbackAttachmentBlobStore FeedbackAttachmentBlobStore;
    private readonly IProfileEmailLookup ProfileEmailLookup;
    private readonly FeedbackOwnerNames FeedbackOwnerNames;
    private readonly IEmailSender EmailSender;
    private readonly IAppBaseUrlAccessor AppBaseUrlAccessor;
    private readonly ILogger<Handler> Logger;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IFeedbackStore feedbackStore,
      IFeedbackAttachmentStore feedbackAttachmentStore,
      IFeedbackAttachmentBlobStore feedbackAttachmentBlobStore,
      IProfileEmailLookup profileEmailLookup,
      FeedbackOwnerNames feedbackOwnerNames,
      IEmailSender emailSender,
      IAppBaseUrlAccessor appBaseUrlAccessor,
      ILogger<Handler> logger)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      FeedbackStore = feedbackStore;
      FeedbackAttachmentStore = feedbackAttachmentStore;
      FeedbackAttachmentBlobStore = feedbackAttachmentBlobStore;
      ProfileEmailLookup = profileEmailLookup;
      FeedbackOwnerNames = feedbackOwnerNames;
      EmailSender = emailSender;
      AppBaseUrlAccessor = appBaseUrlAccessor;
      Logger = logger;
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

      if (FeedbackContractMap.ToDomain(request.FeedbackStatus) is not { } feedbackStatus || feedbackStatus == DomainStatus.New)
      {
        return FeedbackProblems.InvalidStatus();
      }

      FeedbackItem? feedbackItem = await FeedbackStore
        .FindAsync(request.FeedbackItemId, cancellationToken)
        .ConfigureAwait(false);
      if (feedbackItem is null)
      {
        return FeedbackProblems.NotFound();
      }

      if (!feedbackItem.CanChangeStatusTo(feedbackStatus))
      {
        return FeedbackProblems.StatusUnchanged(feedbackStatus.ToString());
      }

      feedbackItem.ChangeStatus(feedbackStatus, principalId.Value, DateTimeOffset.UtcNow, currentCaller?.ActingAgentPrincipalId);
      if (!await FeedbackStore.UpdateAsync(feedbackItem, cancellationToken).ConfigureAwait(false))
      {
        return FeedbackProblems.Changed();
      }

      bool filerEmailed = FeedbackStatusRules.NotifiesFiler(request.FeedbackStatus)
        && await FeedbackFilerMail
          .SendStatusChangeAsync(feedbackItem, feedbackStatus, ProfileEmailLookup, EmailSender, AppBaseUrlAccessor, Logger)
          .ConfigureAwait(false);

      FeedbackAdminView feedbackAdminView = await FeedbackContractMap
        .AdminViewAsync(feedbackItem, FeedbackAttachmentStore, FeedbackAttachmentBlobStore, ProfileEmailLookup, FeedbackOwnerNames, cancellationToken)
        .ConfigureAwait(false);
      return new Response(itemFeedbackAdminView: feedbackAdminView, filerEmailed: filerEmailed);
    }
  }
}
