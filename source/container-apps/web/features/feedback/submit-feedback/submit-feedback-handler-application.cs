#region Purpose
// Files one feedback item for the authenticated principal and optionally emails a copy.
#endregion

#region Design
// Owner comes from ICurrentPrincipalAccessor, never from the client. Kind maps by enum name onto
// the domain enum. The store write happens before mail. Mail is best-effort after the commit: the
// email lookup and send run with CancellationToken.None (the row already exists, so a cancelled
// request must not lose its receipt), and any failure other than OperationCanceledException is
// logged as a warning and reported as EmailCopySent=false. The filer always gets the id and
// permalink once the row is stored, so a retry never files a duplicate. Attachment ids are
// checked before File: each must be this principal's unlinked upload, or nothing is filed.
// The pre-check gives the common case a clean 400 without writing. The link itself is
// TryLinkAsync, a conditional write, because a remove or a second submit can run between the
// check and the link. The item is inserted first (the attachment row has a foreign key to it);
// if any TryLink fails or a store throws, every link to the item is undone by item id (so a
// link that committed and then threw is undone too) and the item is removed, so a successful
// rollback never leaves an item with only some of its files. If a rollback step itself throws,
// it is logged at Error and the item can stay filed, possibly partly linked. Once the item is stored, linking and
// rollback run with CancellationToken.None so a cancelled request cannot stop halfway. The
// two rollback steps run independently and log their own failures; the original exception
// is rethrown. Unlinking before the delete matters: the attachment FK cascades, so a delete
// with links still in place would drop those rows and orphan their blobs. If the unlink step
// itself fails, that cascade can still happen; it is logged. A full database transaction
// would need a unit-of-work port spanning both stores; compensation keeps the store ports
// independent. A 400 lists the unavailable ids (pre-check and lost race) so the client can
// drop them from its draft. EmailCopySent is true only
// when the profile already has an email, the filer opted in, and the sender accepted the message. No profile
// row is created. Task 521: AppVersion comes from IAppVersionAccessor (the web-server
// assembly's informational version), never from the client; PagePath passes through from the
// validated command, empty meaning absent. A version longer than the column is cut, not refused. The permalink in the response is the relative path; the message body uses an
// absolute URL when IAppBaseUrlAccessor returns a public origin.
// AppVersion: The server's version, cut to the column length so an unusual build string cannot refuse a filing.
// Task 409: principal is the subject (whose item and authority); a linked agent acting for that
// principal is recorded on the entry as the acting agent (CurrentCaller.ActingAgentPrincipalId).
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using static TimeWarp.Architecture.Features.Feedback.SubmitFeedback;
using DomainKind = TimeWarp.Architecture.Features.Feedback.Domain.FeedbackKind;

public sealed class SubmitFeedback
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private static readonly Action<ILogger, Guid, string, Exception?> LogRollbackFailed =
      LoggerMessage.Define<Guid, string>
      (
        LogLevel.Error,
        new EventId(2, nameof(LogRollbackFailed)),
        "Feedback {FeedbackItemId} could not be rolled back: {RollbackStep} failed"
      );

    private static readonly Action<ILogger, Guid, Exception?> LogEmailCopyFailed =
      LoggerMessage.Define<Guid>
      (
        LogLevel.Warning,
        new EventId(1, nameof(LogEmailCopyFailed)),
        "Feedback {FeedbackItemId} was filed but its email copy failed"
      );

    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IFeedbackStore FeedbackStore;
    private readonly IProfileEmailLookup ProfileEmailLookup;
    private readonly IEmailSender EmailSender;
    private readonly IAppBaseUrlAccessor AppBaseUrlAccessor;
    private readonly ILogger<Handler> Logger;
    private readonly IFeedbackAttachmentStore FeedbackAttachmentStore;
    private readonly IAppVersionAccessor AppVersionAccessor;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IFeedbackStore feedbackStore,
      IProfileEmailLookup profileEmailLookup,
      IEmailSender emailSender,
      IAppBaseUrlAccessor appBaseUrlAccessor,
      ILogger<Handler> logger,
      IFeedbackAttachmentStore feedbackAttachmentStore,
      IAppVersionAccessor appVersionAccessor)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      FeedbackStore = feedbackStore;
      ProfileEmailLookup = profileEmailLookup;
      EmailSender = emailSender;
      AppBaseUrlAccessor = appBaseUrlAccessor;
      Logger = logger;
      FeedbackAttachmentStore = feedbackAttachmentStore;
      AppVersionAccessor = appVersionAccessor;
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

      if (!Enum.TryParse(request.FeedbackKind.ToString(), out DomainKind feedbackKind) || !Enum.IsDefined(feedbackKind))
      {
        return new SharedProblemDetails
        {
          Title = "Invalid kind",
          Status = 400,
          Detail = "Kind must be a defined feedback kind."
        };
      }

      List<FeedbackAttachmentId> requested = request.AttachmentIds ?? [];
      if (requested.Count > FeedbackAttachment.MaxPerItem || requested.Distinct().Count() != requested.Count)
      {
        return FeedbackProblems.AttachmentUnavailable();
      }

      List<FeedbackAttachment> attachments = [];
      List<FeedbackAttachmentId> unavailable = [];
      foreach (FeedbackAttachmentId feedbackAttachmentId in requested)
      {
        FeedbackAttachment? feedbackAttachment = await FeedbackAttachmentStore
          .FindAsync(feedbackAttachmentId, cancellationToken)
          .ConfigureAwait(false);
        if (feedbackAttachment is null
          || feedbackAttachment.OwnerPrincipalId != principalId.Value
          || feedbackAttachment.FeedbackItemId is not null)
        {
          unavailable.Add(feedbackAttachmentId);
          continue;
        }

        attachments.Add(feedbackAttachment);
      }

      if (unavailable.Count > 0)
      {
        return FeedbackProblems.AttachmentUnavailable(unavailable);
      }

      var feedbackItem = FeedbackItem.File(
        principalId.Value,
        feedbackKind,
        request.Title,
        request.Body,
        DateTimeOffset.UtcNow,
        appVersion: AppVersion(),
        pagePath: string.IsNullOrEmpty(request.PagePath) ? null : request.PagePath,
        filedByAgentPrincipalId: currentCaller?.ActingAgentPrincipalId);
      await FeedbackStore.AddAsync(feedbackItem, cancellationToken).ConfigureAwait(false);
      FeedbackAttachmentId? lostFeedbackAttachmentId = await LinkAllOrRollBackAsync(principalId.Value, feedbackItem.Id, attachments)
        .ConfigureAwait(false);
      if (lostFeedbackAttachmentId is { } lostIdFeedbackAttachmentId)
      {
        return FeedbackProblems.AttachmentUnavailable([lostIdFeedbackAttachmentId]);
      }

      string permalink = FeedbackPermalink.For(feedbackItem.Id);
      bool emailCopySent = request.EmailCopy
        && await TrySendCopyAsync(principalId.Value, feedbackItem, feedbackKind, permalink).ConfigureAwait(false);

      return new Response(
        feedbackItemId: feedbackItem.Id,
        permalink: permalink,
        feedbackKind: request.FeedbackKind,
        title: feedbackItem.Title,
        body: feedbackItem.Body,
        emailCopySent: emailCopySent,
        attachmentIds: attachments.ConvertAll(feedbackAttachment => feedbackAttachment.Id));
    }

    private string? AppVersion()
    {
      string? version = AppVersionAccessor.GetVersion()?.Trim();
      return version is { Length: > FeedbackItem.MaxAppVersionLength }
        ? version[..FeedbackItem.MaxAppVersionLength]
        : version;
    }

    private async Task<FeedbackAttachmentId?> LinkAllOrRollBackAsync(
      PrincipalId ownerPrincipalId,
      FeedbackItemId feedbackItemId,
      List<FeedbackAttachment> attachments)
    {
      try
      {
        foreach (FeedbackAttachment feedbackAttachment in attachments)
        {
          bool ok = await FeedbackAttachmentStore
            .TryLinkAsync(feedbackAttachment.Id, ownerPrincipalId, feedbackItemId, CancellationToken.None)
            .ConfigureAwait(false);
          if (!ok)
          {
            await RollBackAsync(feedbackItemId).ConfigureAwait(false);
            return feedbackAttachment.Id;
          }
        }
      }
      catch
      {
        await RollBackAsync(feedbackItemId).ConfigureAwait(false);
        throw;
      }

      return null;
    }

    private async Task RollBackAsync(FeedbackItemId feedbackItemId)
    {
      try
      {
        await FeedbackAttachmentStore.UnlinkAllAsync(feedbackItemId, CancellationToken.None).ConfigureAwait(false);
      }
      catch (Exception exception)
      {
        LogRollbackFailed(Logger, feedbackItemId.Value, "unlink", exception);
      }

      try
      {
        await FeedbackStore.RemoveAsync(feedbackItemId, CancellationToken.None).ConfigureAwait(false);
      }
      catch (Exception exception)
      {
        LogRollbackFailed(Logger, feedbackItemId.Value, "remove item", exception);
      }
    }

    private async Task<bool> TrySendCopyAsync(PrincipalId ownerPrincipalId, FeedbackItem feedbackItem, DomainKind feedbackKind, string permalink)
    {
      try
      {
        string? email = await ProfileEmailLookup
          .FindEmailAsync(ownerPrincipalId, CancellationToken.None)
          .ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(email))
        {
          return false;
        }

        EmailSendResult emailSendResult = await EmailSender.SendAsync(
          new EmailMessage(email, $"Feedback {feedbackItem.Id.Value:D}", BuildBody(feedbackItem, feedbackKind, permalink), MailCategory.Transactional) { IsFeedback = true },
          CancellationToken.None).ConfigureAwait(false);
        return emailSendResult.EmailSendStatus == EmailSendStatus.Accepted;
      }
      catch (Exception exception) when (exception is not OperationCanceledException)
      {
        LogEmailCopyFailed(Logger, feedbackItem.Id.Value, exception);
        return false;
      }
    }

    private string BuildBody(FeedbackItem feedbackItem, DomainKind feedbackKind, string permalink)
    {
      Uri? baseUrlUri = AppBaseUrlAccessor.GetBaseUrl();
      string link = baseUrlUri is null
        ? permalink
        : baseUrlUri.AbsoluteUri.TrimEnd('/') + permalink;
      return
        $"""
        Id: {feedbackItem.Id.Value:D}
        Kind: {feedbackKind}
        Title: {feedbackItem.Title}
        Permalink: {link}

        {feedbackItem.Body}
        """;
    }
  }
}
