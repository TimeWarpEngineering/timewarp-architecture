#region Purpose
// Bind durable operations to a slice and resolve Feedback's pre-migration keys.
#endregion

#region Design
// Empty bodies are forbidden. A zero-length object is therefore an unambiguous
// tombstone, atomically replacing live bytes without ever freeing their name.
// Only Feedback can resolve old two-Guid keys, including after an owner merge.
#endregion

namespace TimeWarp.Architecture.Blobs;

public abstract class DurableBlobStore : IBlobStore
{
  protected DurableBlobStore(string slice, TimeProvider timeProvider)
  {
    BlobName.Create(slice, "validation");
    ArgumentOutOfRangeException.ThrowIfGreaterThan(slice.Length, MemoryBlobStore.SliceMaxLength);
    Slice = slice;
    TimeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
  }

  public abstract string StoreIdentity { get; }
  public string Slice { get; }
  protected TimeProvider TimeProvider { get; }

  public async Task<BlobPutResult> PutAsync(BlobName blobName, Stream contentStream, BlobPutPolicy blobPutPolicy, CancellationToken cancellationToken = default)
  {
    string key = Key(blobName);
    string? legacy = Legacy(blobName);
    if (legacy is not null && await LengthAsync(legacy, cancellationToken).ConfigureAwait(false) is not null)
    {
      return new BlobPutResult.Rejected(BlobPutRejection.AlreadyExists);
    }

    return await WriteAsync(key, contentStream, blobPutPolicy, cancellationToken).ConfigureAwait(false);
  }

  public async Task<Stream?> OpenReadAsync(BlobName blobName, CancellationToken cancellationToken = default)
  {
    (string? key, _) = await ResolveAsync(blobName, cancellationToken).ConfigureAwait(false);
    return key is null ? null : await ReadAsync(key, cancellationToken).ConfigureAwait(false);
  }

  public async Task<bool> ExistsAsync(BlobName blobName, CancellationToken cancellationToken = default) =>
    await GetLengthAsync(blobName, cancellationToken).ConfigureAwait(false) is not null;

  public async Task<long?> GetLengthAsync(BlobName blobName, CancellationToken cancellationToken) =>
    (await ResolveAsync(blobName, cancellationToken).ConfigureAwait(false)).Length;

  public async Task DeleteAsync(BlobName blobName, CancellationToken cancellationToken = default)
  {
    (string? key, _) = await ResolveAsync(blobName, cancellationToken).ConfigureAwait(false);
    if (key is not null)
    {
      await RetireAsync(key, cancellationToken).ConfigureAwait(false);
    }
  }

  protected abstract Task<long?> LengthAsync(string key, CancellationToken cancellationToken);
  protected abstract Task<Stream?> ReadAsync(string key, CancellationToken cancellationToken);
  protected abstract Task RetireAsync(string key, CancellationToken cancellationToken);
  protected abstract Task<BlobPutResult> WriteAsync(string key, Stream contentStream, BlobPutPolicy blobPutPolicy, CancellationToken cancellationToken);

  private async Task<(string? Key, long? Length)> ResolveAsync(BlobName blobName, CancellationToken cancellationToken)
  {
    string key = Key(blobName);
    long? length = await LengthAsync(key, cancellationToken).ConfigureAwait(false);
    if (length is null && Legacy(blobName) is string legacy)
    {
      key = legacy;
      length = await LengthAsync(key, cancellationToken).ConfigureAwait(false);
    }

    return length > 0 ? (key, length) : (null, null);
  }

  private string Key(BlobName blobName)
  {
    BlobName.ThrowIfUninitialized(blobName);
    return $"{Slice}/{blobName.Scope}/{blobName.Name}";
  }

  private string? Legacy(BlobName blobName) =>
    Slice == "feedback" && Guid.TryParseExact(blobName.Scope, "N", out _) && Guid.TryParseExact(blobName.Name, "N", out _)
      ? $"{blobName.Scope}/{blobName.Name}" : null;
}
