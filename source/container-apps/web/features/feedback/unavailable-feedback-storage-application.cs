#region Purpose
// The feedback store ports for a host with no database: nothing to read, and every write refused.
#endregion

#region Design
// Task 522 removed the in-memory feedback stores. A host built with the postgres flag but no
// connection string (an unconfigured consumer, the direct-hosted Web.Server integration tests)
// still registers the feedback handlers, and Development validates every registration at build,
// so the ports need an implementation. This is it, the same shape as UnavailableProtectedSecretStore:
// FeedbackModule registers it, and PostgresDbModule replaces it with the EF stores when a
// connection string is present (Azure replaces the byte port when configured).
// Reads are empty: there are no filings. Writes throw so a filing or an upload is never reported
// as saved when nothing keeps it; that is the loss task 352 and task 522 removed. Deletes and
// unlinks of rows that cannot exist are no-ops.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Application;

public sealed class UnavailableFeedbackStorage : IFeedbackStore, IFeedbackAttachmentStore, IFeedbackAttachmentBlobStore
{
  private const string Unavailable =
    "Feedback storage is not available on this host. Configure a Postgres connection string.";

  public Task AddAsync(FeedbackItem feedbackItem, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(feedbackItem);
    throw new InvalidOperationException(Unavailable);
  }

  public Task<FeedbackItem?> FindAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult<FeedbackItem?>(null);
  }

  public Task<IReadOnlyList<FeedbackItem>> ListByOwnerAsync(
    PrincipalId ownerPrincipalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult<IReadOnlyList<FeedbackItem>>([]);
  }

  public Task<FeedbackPage> ListAllAsync(FeedbackListFilter feedbackListFilter, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(feedbackListFilter);
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult(new FeedbackPage([], 0));
  }

  public Task<bool> UpdateAsync(FeedbackItem feedbackItem, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(feedbackItem);
    throw new InvalidOperationException(Unavailable);
  }

  public Task RemoveAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.CompletedTask;
  }

  public Task AddAsync(FeedbackAttachment feedbackAttachment, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(feedbackAttachment);
    throw new InvalidOperationException(Unavailable);
  }

  public Task<FeedbackAttachment?> FindAsync(FeedbackAttachmentId feedbackAttachmentId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult<FeedbackAttachment?>(null);
  }

  public Task<IReadOnlyList<FeedbackAttachment>> ListByItemAsync(
    FeedbackItemId feedbackItemId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult<IReadOnlyList<FeedbackAttachment>>([]);
  }

  public Task<int> CountUnlinkedByOwnerAsync(PrincipalId ownerPrincipalId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult(0);
  }

  public Task<bool> TryLinkAsync(
    FeedbackAttachmentId feedbackAttachmentId,
    PrincipalId ownerPrincipalId,
    FeedbackItemId feedbackItemId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult(false);
  }

  public Task UnlinkAllAsync(FeedbackItemId feedbackItemId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.CompletedTask;
  }

  public Task<IReadOnlyList<FeedbackAttachment>> RemoveExpiredUnlinkedAsync(
    PrincipalId ownerPrincipalId,
    DateTimeOffset uploadedBefore,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult<IReadOnlyList<FeedbackAttachment>>([]);
  }

  public Task RemoveAsync(FeedbackAttachmentId feedbackAttachmentId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.CompletedTask;
  }

  public Task PutAsync(
    string key,
    byte[] content,
    string contentType,
    CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    ArgumentNullException.ThrowIfNull(content);
    throw new InvalidOperationException(Unavailable);
  }

  public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult<Stream?>(null);
  }

  public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult(false);
  }

  public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    cancellationToken.ThrowIfCancellationRequested();
    return Task.CompletedTask;
  }
}
