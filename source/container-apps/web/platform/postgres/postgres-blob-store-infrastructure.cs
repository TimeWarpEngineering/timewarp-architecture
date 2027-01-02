#region Purpose
// Store buffered bytea values independently of the metadata transaction.
#endregion

#region Design
// Reuse the existing payload table. ON CONFLICT handles concurrent puts without
// replacing a live row or tombstone and without flushing unrelated tracked changes.
#endregion

namespace TimeWarp.Architecture.Blobs;

public sealed class PostgresBlobStore(PostgresDbContext postgresDbContext, string slice, TimeProvider timeProvider)
  : DurableBlobStore(slice, timeProvider)
{
  public override string StoreIdentity => "postgres";

  protected override Task<long?> LengthAsync(string key, CancellationToken cancellationToken) =>
    postgresDbContext.FeedbackAttachmentBytesDbSet.Where(feedbackAttachmentBytes => feedbackAttachmentBytes.StorageKey == key)
      .Select(feedbackAttachmentBytes => (long?)feedbackAttachmentBytes.Content.Length).FirstOrDefaultAsync(cancellationToken);

  protected override async Task<Stream?> ReadAsync(string key, CancellationToken cancellationToken)
  {
    byte[]? content = await postgresDbContext.FeedbackAttachmentBytesDbSet.Where(feedbackAttachmentBytes => feedbackAttachmentBytes.StorageKey == key)
      .Select(feedbackAttachmentBytes => feedbackAttachmentBytes.Content).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
    return content is { Length: > 0 } ? new MemoryStream(content, writable: false) : null;
  }

  protected override async Task RetireAsync(string key, CancellationToken cancellationToken) =>
    await postgresDbContext.FeedbackAttachmentBytesDbSet.Where(feedbackAttachmentBytes => feedbackAttachmentBytes.StorageKey == key)
      .ExecuteUpdateAsync(updateSettersBuilder => updateSettersBuilder.SetProperty(feedbackAttachmentBytes => feedbackAttachmentBytes.Content, Array.Empty<byte>()), cancellationToken)
      .ConfigureAwait(false);

  protected override Task<BlobPutResult> WriteAsync(string key, Stream contentStream, BlobPutPolicy blobPutPolicy, CancellationToken cancellationToken) =>
    BlobUpload.WriteAsync(key, contentStream, blobPutPolicy, TimeProvider, async (body, writeCancellationToken) =>
    {
      int affected = 0;
      await PostgresSave.ExecuteAsync(postgresDbContext, async () =>
      {
        affected = await postgresDbContext.Database.ExecuteSqlAsync(
          $"INSERT INTO feedback.feedback_attachment_bytes (\"StorageKey\", \"Content\") VALUES ({key}, {body}) ON CONFLICT DO NOTHING",
          writeCancellationToken).ConfigureAwait(false);
      }, writeCancellationToken).ConfigureAwait(false);
      return affected == 1;
    }, cancellationToken);
}
