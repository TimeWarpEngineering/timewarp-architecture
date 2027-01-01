#region Purpose
// Snapshot attachment content and validate metadata before a sender builds MIME headers.
#endregion

namespace TimeWarp.Mail;

public sealed class EmailAttachment
{
  public EmailAttachment(string fileName, string mediaType, ReadOnlySpan<byte> bytes, string? contentId = null)
  {
    FileName = EmailMessage.Header(fileName, nameof(fileName));
    MediaType = EmailMessage.Header(mediaType, nameof(mediaType));
    ContentId = contentId is null ? null : EmailMessage.Header(contentId, nameof(contentId));
    Bytes = ImmutableArray.Create(bytes);
  }

  public string FileName { get; }
  public string MediaType { get; }
  public ImmutableArray<byte> Bytes { get; }
  public string? ContentId { get; }
}
