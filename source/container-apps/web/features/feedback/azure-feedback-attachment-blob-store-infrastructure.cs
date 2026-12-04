#region Purpose
// Azure Blob Storage implementation of IFeedbackAttachmentBlobStore.
#endregion

#region Design
// One container client, created from FeedbackAttachments:ConnectionString. The container is
// created on first use, private, and the create is serialized so concurrent uploads share it.
// BlobContainerClient itself is safe to share. Keys are the strings FeedbackAttachment.Create
// assigns. Missing objects read as null and delete as a no-op.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

public sealed class AzureFeedbackAttachmentBlobStore : IFeedbackAttachmentBlobStore, IDisposable
{
  private readonly BlobContainerClient BlobContainerClient;
  private readonly SemaphoreSlim GateSemaphoreSlim = new(1, 1);
  private int Ready;

  public AzureFeedbackAttachmentBlobStore(string connectionString, string containerName)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
    ArgumentException.ThrowIfNullOrWhiteSpace(containerName);
    BlobContainerClient = new BlobContainerClient(connectionString, containerName);
  }

  public async Task PutAsync(
    string key,
    byte[] content,
    string contentType,
    CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    ArgumentNullException.ThrowIfNull(content);
    ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
    await EnsureContainerAsync(cancellationToken).ConfigureAwait(false);
    BlobClient blobClient = BlobContainerClient.GetBlobClient(key);
    await using MemoryStream memoryStream = new(content, writable: false);
    BlobUploadOptions blobUploadOptions = new()
    {
      HttpHeaders = new BlobHttpHeaders { ContentType = contentType },
    };
    await blobClient.UploadAsync(memoryStream, blobUploadOptions, cancellationToken).ConfigureAwait(false);
  }

  public async Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    await EnsureContainerAsync(cancellationToken).ConfigureAwait(false);
    BlobClient blobClient = BlobContainerClient.GetBlobClient(key);
    Azure.Response<bool> existsResponse = await blobClient.ExistsAsync(cancellationToken).ConfigureAwait(false);
    if (!existsResponse.Value)
    {
      return null;
    }

    return await blobClient.OpenReadAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
  }

  public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    await EnsureContainerAsync(cancellationToken).ConfigureAwait(false);
    Azure.Response<bool> existsResponse = await BlobContainerClient.GetBlobClient(key)
      .ExistsAsync(cancellationToken)
      .ConfigureAwait(false);
    return existsResponse.Value;
  }

  public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key);
    await EnsureContainerAsync(cancellationToken).ConfigureAwait(false);
    BlobClient blobClient = BlobContainerClient.GetBlobClient(key);
    await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
  }

  private async Task EnsureContainerAsync(CancellationToken cancellationToken)
  {
    if (Volatile.Read(ref Ready) == 1)
    {
      return;
    }

    await GateSemaphoreSlim.WaitAsync(cancellationToken).ConfigureAwait(false);
    try
    {
      if (Ready == 1)
      {
        return;
      }

      await BlobContainerClient.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken)
        .ConfigureAwait(false);
      Volatile.Write(ref Ready, 1);
    }
    finally
    {
      GateSemaphoreSlim.Release();
    }
  }

  public void Dispose() => GateSemaphoreSlim.Dispose();
}
