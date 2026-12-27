#region Purpose
// Postgres-backed IFeedbackAttachmentBlobStore for hosts without Azure Blob Storage.
#endregion

#region Design
// Scoped, depends on PostgresDbContext. PostgresDbModule registers it when a connection string
// is present and FeedbackAttachments:ConnectionString is empty, so mode selection is Azure, then
// Postgres. Each call commits on its own: upload writes the bytes before the
// attachment row and deletes them if the row insert throws, and remove deletes the row before
// the bytes, so "row exists" implies "bytes exist". A failure between the two calls leaves
// unreferenced bytes, never a row without bytes.
// Put tries an ExecuteUpdate first and inserts when no row matched, so it replaces like the
// other stores without loading the old bytes. The inserted entity is detached after save so a
// scoped context does not keep up to 5 MiB tracked for the rest of the request.
// Reads are not streamed. EF materializes bytea as byte[]; streaming would need a raw
// NpgsqlDataReader with CommandBehavior.SequentialAccess and a stream that owns the reader,
// command, and connection. FeedbackAttachmentRules.MaxBytes caps a value at 5 MiB, so OpenRead
// loads the column untracked and returns a read-only MemoryStream (seekable, so the download
// endpoint sets Content-Length). Revisit if the size cap grows.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

public sealed class EfFeedbackAttachmentBlobStore : IFeedbackAttachmentBlobStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfFeedbackAttachmentBlobStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task PutAsync(
    string key,
    byte[] content,
    string contentType,
    CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    ArgumentNullException.ThrowIfNull(content);
    _ = contentType;
    cancellationToken.ThrowIfCancellationRequested();
    int replaced = await PostgresDbContext.FeedbackAttachmentBytesDbSet
      .Where(feedbackAttachmentBytes => feedbackAttachmentBytes.StorageKey == key)
      .ExecuteUpdateAsync(updateSettersBuilder => updateSettersBuilder.SetProperty(feedbackAttachmentBytes => feedbackAttachmentBytes.Content, content), cancellationToken)
      .ConfigureAwait(false);
    if (replaced > 0)
    {
      return;
    }

    var feedbackAttachmentBytes = FeedbackAttachmentBytes.Create(key, content);
    PostgresDbContext.FeedbackAttachmentBytesDbSet.Add(feedbackAttachmentBytes);
    try
    {
      await PostgresSave.SaveAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
    }
    finally
    {
      PostgresDbContext.Entry(feedbackAttachmentBytes).State = EntityState.Detached;
    }
  }

  public async Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    cancellationToken.ThrowIfCancellationRequested();
    byte[]? content = await PostgresDbContext.FeedbackAttachmentBytesDbSet.AsNoTracking()
      .Where(feedbackAttachmentBytes => feedbackAttachmentBytes.StorageKey == key)
      .Select(feedbackAttachmentBytes => feedbackAttachmentBytes.Content)
      .FirstOrDefaultAsync(cancellationToken)
      .ConfigureAwait(false);
    return content is null ? null : new MemoryStream(content, writable: false);
  }

  public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.FeedbackAttachmentBytesDbSet
      .AnyAsync(feedbackAttachmentBytes => feedbackAttachmentBytes.StorageKey == key, cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    cancellationToken.ThrowIfCancellationRequested();
    await PostgresDbContext.FeedbackAttachmentBytesDbSet
      .Where(feedbackAttachmentBytes => feedbackAttachmentBytes.StorageKey == key)
      .ExecuteDeleteAsync(cancellationToken)
      .ConfigureAwait(false);
  }
}
