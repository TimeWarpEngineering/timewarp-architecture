#region Purpose
// Validate a bounded upload once, staging chunks privately until the final publish.
#endregion

#region Design
// The signature and scanner contracts require contiguous content. Stage while reading,
// retain one validation buffer, and never expose staged chunks through the read path.
#endregion

namespace TimeWarp.Architecture.Blobs;

public static class BlobUpload
{
  public static async Task<BlobPutResult> WriteAsync(
    string storageKey,
    Stream contentStream,
    BlobPutPolicy blobPutPolicy,
    TimeProvider timeProvider,
    Func<byte[], CancellationToken, Task<bool>> publishAsync,
    CancellationToken cancellationToken,
    Func<ReadOnlyMemory<byte>, CancellationToken, Task>? stageAsync = null,
    int bufferSize = 81920)
  {
    ArgumentNullException.ThrowIfNull(contentStream);
    ArgumentNullException.ThrowIfNull(blobPutPolicy);
    ArgumentNullException.ThrowIfNull(timeProvider);
    ArgumentNullException.ThrowIfNull(publishAsync);
    byte[]? body = await ReadBoundedAsync(contentStream, blobPutPolicy.MaxBytes, stageAsync, bufferSize, cancellationToken).ConfigureAwait(false);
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
    cancellationToken.ThrowIfCancellationRequested();
    if (!await publishAsync(body, cancellationToken).ConfigureAwait(false))
    {
      return new BlobPutResult.Rejected(BlobPutRejection.AlreadyExists);
    }

    return new BlobPutResult.Accepted(
      new BlobReceipt(storageKey, blobPutPolicy.ClaimedContentType, body.Length, sha256Hex, timeProvider.GetUtcNow()));
  }

  private static async Task<byte[]?> ReadBoundedAsync(Stream contentStream, long maxBytes, Func<ReadOnlyMemory<byte>, CancellationToken, Task>? stageAsync, int bufferSize, CancellationToken cancellationToken)
  {
    await using MemoryStream memoryStream = new();
    byte[] buffer = ArrayPool<byte>.Shared.Rent(bufferSize);
    try
    {
      long total = 0;
      while (true)
      {
        long room = Math.Min(maxBytes - total, buffer.Length) + 1;
        int limit = room >= buffer.Length ? buffer.Length : (int)room;
        int read = await contentStream.ReadAtLeastAsync(buffer.AsMemory(0, limit), limit, throwOnEndOfStream: false, cancellationToken).ConfigureAwait(false);
        if (read == 0)
        {
          break;
        }

        total += read;
        if (total > maxBytes)
        {
          return null;
        }

        if (stageAsync is not null)
        {
          await stageAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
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
