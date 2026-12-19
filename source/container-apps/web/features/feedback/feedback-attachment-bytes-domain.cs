#region Purpose
// Postgres row that holds one feedback attachment's bytes, keyed by its storage key.
#endregion

#region Design
// FeedbackAttachmentBytesModel generates this standalone row and its EF mapping.
// The blob port writes the bytes independently of attachment metadata.
// StorageKey is the primary key so the port contract
// (opaque string keys) holds without a second id. There is no foreign key to the
// attachment row: upload writes the bytes before the row, and delete removes the row
// before the bytes, so "row exists" implies "bytes exist" without an ordering constraint
// the database would reject.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

public sealed partial class FeedbackAttachmentBytes
{
  public static FeedbackAttachmentBytes Create(string storageKey, byte[] content)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(storageKey);
    ArgumentNullException.ThrowIfNull(content);
    return new FeedbackAttachmentBytes(storageKey, content);
  }
}
