#region Purpose
// Adds an administrator's private reply to a feedback item and emails it to the filer.
#endregion

#region Design
// The author is the authenticated administrator. Store write before mail; a concurrent writer
// is 409 Changed and nothing is sent. Every admin reply is emailed when the filer's profile has
// an address (task 314 decision 3); FilerEmailed reports the outcome.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using static TimeWarp.Architecture.Features.Feedback.ReplyToFeedback;

public sealed class ReplyToFeedback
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

      FeedbackActivity replyFeedbackActivity = feedbackItem.AddAdminReply(principalId.Value.Value, request.Body, DateTimeOffset.UtcNow);
      if (!await FeedbackStore.UpdateAsync(feedbackItem, cancellationToken).ConfigureAwait(false))
      {
        return FeedbackProblems.Changed();
      }

      bool filerEmailed = await FeedbackFilerMail
        .SendReplyAsync(feedbackItem, replyFeedbackActivity.Body!, ProfileEmailLookup, EmailSender, AppBaseUrlAccessor, Logger)
        .ConfigureAwait(false);

      FeedbackAdminView feedbackAdminView = await FeedbackContractMap
        .AdminViewAsync(feedbackItem, FeedbackAttachmentStore, FeedbackAttachmentBlobStore, ProfileEmailLookup, FeedbackOwnerNames, cancellationToken)
        .ConfigureAwait(false);
      return new Response(itemFeedbackAdminView: feedbackAdminView, filerEmailed: filerEmailed);
    }
  }
}
