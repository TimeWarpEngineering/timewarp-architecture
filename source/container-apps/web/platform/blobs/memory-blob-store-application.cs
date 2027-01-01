#region Purpose
// In-memory IBlobStore for tests and an explicit Memory provider.
#endregion

#region Design
// The body is buffered up to the policy cap, then sniffed and hashed, and only then inserted.
// A second put of the same name leaves the first bytes in place. The memory provider is not
// the durable store: a host module refuses it when durable blob rows are registered. The
// buffer ceiling is 32 MiB because this implementation is not the large-object adapter.
#endregion

namespace TimeWarp.Architecture.Blobs;

public sealed class MemoryBlobStore : IBlobStore
{
  public const int SliceMaxLength = 32;

  public const long BufferCeiling = 32L * 1024L * 1024L;

  private readonly Dictionary<string, byte[]> Objects = new(StringComparer.Ordinal);

  private readonly object Gate = new();

  private readonly TimeProvider TimeProvider;

  public MemoryBlobStore(string slice, TimeProvider timeProvider)
  {
    if (!BlobName.IsSegment(slice, SliceMaxLength))
    {
      throw new ArgumentException("Slice must be a lowercase token.", nameof(slice));
    }

    ArgumentNullException.ThrowIfNull(timeProvider);
    Slice = slice;
    TimeProvider = timeProvider;
  }

  public string Slice { get; }

  public async Task<BlobPutResult> PutAsync(
    BlobName blobName,
    Stream contentStream,
    BlobPutPolicy blobPutPolicy,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(contentStream);
    ArgumentNullException.ThrowIfNull(blobPutPolicy);
    if (blobPutPolicy.MaxBytes > BufferCeiling)
    {
      throw new ArgumentOutOfRangeException(nameof(blobPutPolicy), "Memory blob puts stay within the buffer ceiling.");
    }

    string storageKey = StorageKey(blobName);
    byte[]? body = await ReadBoundedAsync(contentStream, blobPutPolicy.MaxBytes, cancellationToken).ConfigureAwait(false);
    if (body is null)
    {
      return new BlobPutResult.Rejected(BlobPutRejection.TooLarge);
    }

    if (body.Length == 0)
    {
      return new BlobPutResult.Rejected(BlobPutRejection.Empty);
    }

    if (!blobPutPolicy.BlobSignatureMatch(blobPutPolicy.ClaimedContentType, body))
    {
      return new BlobPutResult.Rejected(BlobPutRejection.SignatureMismatch);
    }

    if (blobPutPolicy.BlobContentScanner is not null)
    {
      bool accepted;
      try
      {
        accepted = await blobPutPolicy.BlobContentScanner.AcceptAsync(body, cancellationToken).ConfigureAwait(false);
      }
      catch (OperationCanceledException)
      {
        throw;
      }
      catch (Exception)
      {
        return new BlobPutResult.Rejected(BlobPutRejection.ScanFailed);
      }

      if (!accepted)
      {
        return new BlobPutResult.Rejected(BlobPutRejection.ScanRejected);
      }
    }

    string sha256Hex = Convert.ToHexStringLower(SHA256.HashData(body));
    DateTimeOffset writtenAt = TimeProvider.GetUtcNow();
    lock (Gate)
    {
      if (Objects.ContainsKey(storageKey))
      {
        return new BlobPutResult.Rejected(BlobPutRejection.AlreadyExists);
      }

      Objects.Add(storageKey, body);
    }

    return new BlobPutResult.Accepted(
      new BlobReceipt(storageKey, blobPutPolicy.ClaimedContentType, body.Length, sha256Hex, writtenAt));
  }

  public Task<Stream?> OpenReadAsync(BlobName blobName, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    lock (Gate)
    {
      if (!Objects.TryGetValue(StorageKey(blobName), out byte[]? body))
      {
        return Task.FromResult<Stream?>(null);
      }

      return Task.FromResult<Stream?>(new MemoryStream(body, writable: false));
    }
  }

  public Task<bool> ExistsAsync(BlobName blobName, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    lock (Gate)
    {
      return Task.FromResult(Objects.ContainsKey(StorageKey(blobName)));
    }
  }

  public Task DeleteAsync(BlobName blobName, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    lock (Gate)
    {
      Objects.Remove(StorageKey(blobName));
    }

    return Task.CompletedTask;
  }

  private string StorageKey(BlobName blobName) => $"{Slice}/{blobName.Scope}/{blobName.Name}";

  private static async Task<byte[]?> ReadBoundedAsync(Stream contentStream, long maxBytes, CancellationToken cancellationToken)
  {
    await using MemoryStream memoryStream = new();
    byte[] buffer = ArrayPool<byte>.Shared.Rent(81920);
    try
    {
      long total = 0;
      while (true)
      {
        int read = await contentStream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
        if (read == 0)
        {
          break;
        }

        total += read;
        if (total > maxBytes)
        {
          return null;
        }

        await memoryStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
      }
    }
    finally
    {
      ArrayPool<byte>.Shared.Return(buffer);
    }

    return memoryStream.ToArray();
  }
}
