#region Purpose
// Stores one unlinked attachment for the authenticated principal.
#endregion

#region Design
// The owner comes from ICurrentPrincipalAccessor. The stream is read once, under the size
// cap, and checked against the claimed type before publication. A principal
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
// Keep the blob if the row insert throws. A lost commit reply can leave a live row.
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
    private readonly IBlobStore BlobStore;
    private readonly ILogger<Handler> Logger;
    private readonly IBlobContentScanner? BlobContentScanner;

    public Handler(
      ICurrentPrincipalAccessor currentPrincipalAccessor,
      IFeedbackAttachmentStore feedbackAttachmentStore,
      [FromKeyedServices(FeedbackAttachmentContent.Slice)] IBlobStore blobStore,
      ILogger<Handler> logger,
      IBlobContentScanner? blobContentScanner = null)
    {
      CurrentPrincipalAccessor = currentPrincipalAccessor;
      FeedbackAttachmentStore = feedbackAttachmentStore;
      BlobStore = blobStore;
      Logger = logger;
      BlobContentScanner = blobContentScanner;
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

      PrincipalId ownerPrincipalId = principalId.Value;
      DateTimeOffset now = DateTimeOffset.UtcNow;
      IReadOnlyList<FeedbackAttachment> expired = await FeedbackAttachmentStore
        .RemoveExpiredUnlinkedAsync(ownerPrincipalId, now - FeedbackAttachmentRules.PendingLifetime, CancellationToken.None)
        .ConfigureAwait(false);
      foreach (FeedbackAttachment staleFeedbackAttachment in expired)
      {
        try
        {
          await BlobStore.DeleteAsync(FeedbackAttachmentContent.Name(staleFeedbackAttachment.StorageKey), CancellationToken.None).ConfigureAwait(false);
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

      var feedbackAttachmentId = FeedbackAttachmentId.New();
      var blobName = BlobName.Create($"{ownerPrincipalId:N}", $"{feedbackAttachmentId.Value:N}");
      BlobPutResult blobPutResult = await BlobStore.PutAsync(blobName, request.ContentStream,
        new BlobPutPolicy(FeedbackAttachmentRules.MaxBytes, contentType, FeedbackAttachmentContent.Matches, BlobContentScanner), cancellationToken)
        .ConfigureAwait(false);
      if (blobPutResult is BlobPutResult.Rejected rejected)
      {
        return rejected.BlobPutRejection switch
        {
          BlobPutRejection.Empty => FeedbackProblems.EmptyFile(),
          BlobPutRejection.TooLarge => FeedbackProblems.TooLarge(),
          BlobPutRejection.SignatureMismatch => FeedbackProblems.UnsupportedMedia(),
          BlobPutRejection.AlreadyExists => FeedbackProblems.NameConflict(),
          BlobPutRejection.ScanRejected => FeedbackProblems.ScanRejected(),
          BlobPutRejection.ScanFailed => FeedbackProblems.ScanFailed(),
          _ => throw new InvalidOperationException($"Unknown blob rejection {rejected.BlobPutRejection}."),
        };
      }

      BlobReceipt blobReceipt = ((BlobPutResult.Accepted)blobPutResult).BlobReceipt;
      var feedbackAttachment = FeedbackAttachment.Create(
        ownerPrincipalId, fileName, blobReceipt.ContentType, blobReceipt.Length, blobReceipt.WrittenAt, feedbackAttachmentId);
      if (feedbackAttachment.StorageKey != blobReceipt.StorageKey)
      {
        throw new InvalidOperationException("Unexpected Feedback blob key.");
      }

      await FeedbackAttachmentStore.AddAsync(feedbackAttachment, cancellationToken).ConfigureAwait(false);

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
