#region Purpose
// Stores one unlinked attachment for the authenticated principal.
#endregion

#region Design
// The owner comes from ICurrentPrincipalAccessor. The stream is read once, under the size
// cap, and checked against the claimed type before either store is touched. A principal
// may hold at most FeedbackAttachment.MaxPerItem unlinked files so a draft cannot grow
// without bound. Before counting, the caller's own unlinked files older than
// FeedbackAttachmentRules.PendingLifetime are deleted, row then blob: the draft list lives
// only in the browser, so files from a lost draft would otherwise hold the cap forever.
// Expiry runs with CancellationToken.None so a cancelled upload cannot strand rows already
// deleted, and each blob delete is best-effort: a failure is logged and the rest continue,
// so one bad blob neither fails the upload nor orphans the others. A blob that fails to
// delete is orphaned (its row is gone); the log names its key.
// A draft left open longer than PendingLifetime loses its earlier uploads this way; submit
// then lists them as unavailable and the form drops them with a message.
// The count and the insert are two calls, so concurrent uploads from one person can pass
// the cap by a few files; the cap bounds abuse, not an exact quota.
// The blob is written first; if the row insert throws, the blob is deleted.
// The response members come from FeedbackContractMap.Project, the attachment projection
// GetFeedback and FeedbackAdminView share (task 479); the handler wraps it with named arguments.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

using static TimeWarp.Architecture.Features.Feedback.UploadFeedbackAttachment;

public sealed class UploadFeedbackAttachment
{
  public sealed class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private static readonly Action<ILogger, string, Exception?> LogExpiredBlobDeleteFailed =
      LoggerMessage.Define<string>
      (
        LogLevel.Warning,
        new EventId(1, nameof(LogExpiredBlobDeleteFailed)),
        "Expired feedback attachment blob {StorageKey} could not be deleted"
      );

    private readonly ICurrentPrincipalAccessor CurrentPrincipalAccessor;
    private readonly IFeedbackAttachmentStore FeedbackAttachmentStore;
    private readonly IFeedbackAttachmentBlobStore FeedbackAttachmentBlobStore;
    private readonly ILogger<Handler> Logger;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IFeedbackAttachmentStore feedbackAttachmentStore,
      IFeedbackAttachmentBlobStore feedbackAttachmentBlobStore,
      ILogger<Handler> logger)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      FeedbackAttachmentStore = feedbackAttachmentStore;
      FeedbackAttachmentBlobStore = feedbackAttachmentBlobStore;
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

      string? fileName = FeedbackAttachmentNames.Normalize(request.FileName);
      if (fileName is null)
      {
        return FeedbackProblems.InvalidFileName();
      }

      string? contentType = FeedbackAttachmentRules.CanonicalContentType(request.ContentType);
      if (contentType is null)
      {
        return FeedbackProblems.UnsupportedMedia();
      }

      OneOf<byte[], SharedProblemDetails> body = await FeedbackAttachmentContent
        .ReadAsync(request.ContentStream, contentType, cancellationToken)
        .ConfigureAwait(false);
      if (body.IsT1)
      {
        return body.AsT1;
      }

      byte[] bytes = body.AsT0;
      PrincipalId ownerPrincipalId = principalId.Value;
      DateTimeOffset now = DateTimeOffset.UtcNow;
      IReadOnlyList<FeedbackAttachment> expired = await FeedbackAttachmentStore
        .RemoveExpiredUnlinkedAsync(ownerPrincipalId, now - FeedbackAttachmentRules.PendingLifetime, CancellationToken.None)
        .ConfigureAwait(false);
      foreach (FeedbackAttachment staleFeedbackAttachment in expired)
      {
        try
        {
          await FeedbackAttachmentBlobStore.DeleteAsync(staleFeedbackAttachment.StorageKey, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
          LogExpiredBlobDeleteFailed(Logger, staleFeedbackAttachment.StorageKey, exception);
        }
      }

      int pending = await FeedbackAttachmentStore
        .CountUnlinkedByOwnerAsync(ownerPrincipalId, cancellationToken)
        .ConfigureAwait(false);
      if (pending >= FeedbackAttachment.MaxPerItem)
      {
        return FeedbackProblems.TooManyAttachments();
      }

      var feedbackAttachment = FeedbackAttachment.Create(
        ownerPrincipalId,
        fileName,
        contentType,
        bytes.LongLength,
        now);

      await FeedbackAttachmentBlobStore
        .PutAsync(feedbackAttachment.StorageKey, bytes, contentType, cancellationToken)
        .ConfigureAwait(false);
      try
      {
        await FeedbackAttachmentStore.AddAsync(feedbackAttachment, cancellationToken).ConfigureAwait(false);
      }
      catch
      {
        await FeedbackAttachmentBlobStore.DeleteAsync(feedbackAttachment.StorageKey, CancellationToken.None).ConfigureAwait(false);
        throw;
      }

      FeedbackContractMap.AttachmentProjection attachmentProjection = FeedbackContractMap.Project(feedbackAttachment);
      return new Response(
        feedbackAttachmentId: attachmentProjection.FeedbackAttachmentId,
        fileName: attachmentProjection.FileName,
        contentType: attachmentProjection.ContentType,
        size: attachmentProjection.Size,
        downloadPath: attachmentProjection.DownloadPath);
    }
  }
}
