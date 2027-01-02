#region Purpose
// One file owned by the principal who uploaded it, optionally linked to a feedback item.
#endregion

#region Design
// Not an aggregate root. A second root in Features.Feedback makes the feedback operation
// group ambiguous (TWA0043). AggregateVersionConvention would make Version a concurrency
// token; the configuration maps Version and does not mark it as one, and it owns the optional
// cascade foreign key.
// The rules hold through Create and the store's conditional writes, not a save-time validator.
// Create rejects an empty owner, a file name Normalize refuses, a content type outside
// AllowedContentTypes, and a size outside 1..MaxBytes, and assigns StorageKey. The store's
// TryLinkAsync and UnlinkAllAsync are single ExecuteUpdateAsync statements, so they never load
// the entity or call SaveChanges. TryLinkAsync's Where clause carries the owner and
// still-unlinked conditions; UnlinkAllAsync's carries the item id.
// AddAsync persists the pending attachment built by Create. AggregateDbContext validates roots,
// so the attachment has no save-time validator.
// The store calls neither Link nor Unlink. Link has no caller identity, so it cannot check the
// owner: that check is only in TryLinkAsync's Where clause. Link's empty item id check has no
// counterpart in the store.
// UnlinkAllAsync exists only so a filing that could not link every attachment can undo the
// links it made before the item is removed. FeedbackItemId stays null until submit. Pending
// attachments are visible only to the uploader. Limits duplicate FeedbackAttachmentRules
// because domain does not reference contracts. StorageKey has the shape feedback/{owner:N}/{attachment:N}
// with no leading slash.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Domain;

public sealed partial class FeedbackAttachment
{
  public const int MaxBytes = 5 * 1024 * 1024;

  public const int MaxPerItem = 8;

  public static readonly string[] AllowedContentTypes =
  [
    "image/png",
    "image/jpeg",
    "image/gif",
    "image/webp",
    "application/pdf",
    "text/plain",
  ];

  public static FeedbackAttachment Create(
    PrincipalId ownerPrincipalId,
    string fileName,
    string contentType,
    long size,
    DateTimeOffset uploadedAt,
    FeedbackAttachmentId? assignedFeedbackAttachmentId = null)
  {
    if (ownerPrincipalId.IsEmpty)
    {
      throw new ArgumentException("Owner principal id must be non-empty.", nameof(ownerPrincipalId));
    }

    string? normalized = FeedbackAttachmentNames.Normalize(fileName);
    if (normalized is null)
    {
      throw new ArgumentException("File name is not storable.", nameof(fileName));
    }

    if (string.IsNullOrWhiteSpace(contentType)
      || !AllowedContentTypes.Contains(contentType, StringComparer.Ordinal))
    {
      throw new ArgumentException("Content type is not allowed.", nameof(contentType));
    }

    if (size is <= 0 or > MaxBytes)
    {
      throw new ArgumentOutOfRangeException(nameof(size), "Size must be between 1 and MaxBytes.");
    }

    FeedbackAttachmentId feedbackAttachmentId = assignedFeedbackAttachmentId ?? FeedbackAttachmentId.New();
    if (feedbackAttachmentId.IsEmpty)
    {
      throw new ArgumentException("Attachment id must be non-empty.", nameof(assignedFeedbackAttachmentId));
    }

    string storageKey = $"feedback/{ownerPrincipalId:N}/{feedbackAttachmentId.Value:N}";
    return new FeedbackAttachment(feedbackAttachmentId, ownerPrincipalId, null, normalized, contentType, size, storageKey, uploadedAt);
  }

  public void Link(FeedbackItemId feedbackItemId)
  {
    if (feedbackItemId.IsEmpty)
    {
      throw new ArgumentException("Feedback item id must be non-empty.", nameof(feedbackItemId));
    }

    if (FeedbackItemId is not null)
    {
      throw new InvalidOperationException("Attachment is already linked.");
    }

    FeedbackItemId = feedbackItemId;
  }

  public void Unlink(FeedbackItemId feedbackItemId)
  {
    if (FeedbackItemId != feedbackItemId)
    {
      throw new InvalidOperationException("Attachment is not linked to this item.");
    }

    FeedbackItemId = null;
  }
}
