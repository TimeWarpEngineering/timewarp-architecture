#region Purpose
// Best-effort email to a feedback filer: admin replies and notifying status changes.
#endregion

#region Design
// Task 314 decisions 2 and 3 reuse the 273 receipt path: IProfileEmailLookup for the address
// (no profile row is created) and IEmailSender for the send. Mail runs after the store write
// with CancellationToken.None, like the receipt, so a cancelled request cannot lose a mail for
// a change that already committed. Any failure other than cancellation is logged as a warning
// and reported as false; the write is never undone because mail failed. The permalink becomes
// absolute when IAppBaseUrlAccessor knows the public origin. Internal notes never reach here.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

internal static class FeedbackFilerMail
{
  private static readonly Action<ILogger, Guid, Exception?> LogFilerMailFailed =
    LoggerMessage.Define<Guid>
    (
      LogLevel.Warning,
      new EventId(3, nameof(LogFilerMailFailed)),
      "Feedback {FeedbackItemId} was updated but the email to its filer failed"
    );

  public static Task<bool> SendReplyAsync(
    FeedbackItem feedbackItem,
    string reply,
    IProfileEmailLookup profileEmailLookup,
    IEmailSender emailSender,
    IAppBaseUrlAccessor appBaseUrlAccessor,
    ILogger logger) =>
    TrySendAsync(
      feedbackItem,
      $"Reply to your feedback {feedbackItem.Id.Value:D}",
      $"""
      An administrator replied to your feedback "{feedbackItem.Title}".

      {reply}

      Open it: {Link(feedbackItem, appBaseUrlAccessor)}
      """,
      profileEmailLookup,
      emailSender,
      logger);

  public static Task<bool> SendStatusChangeAsync(
    FeedbackItem feedbackItem,
    Domain.FeedbackStatus feedbackStatus,
    IProfileEmailLookup profileEmailLookup,
    IEmailSender emailSender,
    IAppBaseUrlAccessor appBaseUrlAccessor,
    ILogger logger) =>
    TrySendAsync(
      feedbackItem,
      $"Your feedback {feedbackItem.Id.Value:D} is {feedbackStatus}",
      $"""
      Your feedback "{feedbackItem.Title}" is now {feedbackStatus}.

      Open it: {Link(feedbackItem, appBaseUrlAccessor)}
      """,
      profileEmailLookup,
      emailSender,
      logger);

  private static async Task<bool> TrySendAsync(
    FeedbackItem feedbackItem,
    string subject,
    string body,
    IProfileEmailLookup profileEmailLookup,
    IEmailSender emailSender,
    ILogger logger)
  {
    try
    {
      string? email = await profileEmailLookup
        .FindEmailAsync(feedbackItem.OwnerPrincipalId, CancellationToken.None)
        .ConfigureAwait(false);
      if (string.IsNullOrWhiteSpace(email))
      {
        return false;
      }

      EmailSendResult emailSendResult = await emailSender.SendAsync(new EmailMessage(email, subject, body, MailCategory.Transactional) { IsFeedback = true }, CancellationToken.None)
        .ConfigureAwait(false);
      return emailSendResult.EmailSendStatus == EmailSendStatus.Accepted;
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      LogFilerMailFailed(logger, feedbackItem.Id.Value, exception);
      return false;
    }
  }

  private static string Link(FeedbackItem feedbackItem, IAppBaseUrlAccessor appBaseUrlAccessor)
  {
    string permalink = FeedbackPermalink.For(feedbackItem.Id);
    Uri? baseUrlUri = appBaseUrlAccessor.GetBaseUrl();
    return baseUrlUri is null ? permalink : baseUrlUri.AbsoluteUri.TrimEnd('/') + permalink;
  }
}
