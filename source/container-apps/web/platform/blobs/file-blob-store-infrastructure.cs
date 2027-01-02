#region Purpose
// Publish validated uploads by atomic rename within a private filesystem root.
#endregion

#region Design
// Flush the file to disk before publishing durable bytes and returning a receipt.
// The parent directory entry is not fsynced. Rename durability across power loss
// depends on the filesystem and mount settings.
#endregion

namespace TimeWarp.Architecture.Blobs;

public sealed class FileBlobStore(string slice, TimeProvider timeProvider, string root) : DurableBlobStore(slice, timeProvider)
{
  private readonly string Root = Path.GetFullPath(root);

  public override string StoreIdentity => $"file:{Path.TrimEndingDirectorySeparator(Root)}";

  protected override Task<long?> LengthAsync(string key, CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();
    FileInfo fileInfo = new(Path.Combine(Root, key));
    return Task.FromResult<long?>(fileInfo.Exists ? fileInfo.Length : null);
  }

  protected override Task<Stream?> ReadAsync(string key, CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult<Stream?>(File.Open(Path.Combine(Root, key), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete));
  }

  protected override async Task RetireAsync(string key, CancellationToken cancellationToken)
  {
    string path = Path.Combine(Root, key);
    string temporary = $"{path}.{Guid.NewGuid():N}";
    try
    {
      await File.WriteAllBytesAsync(temporary, Array.Empty<byte>(), cancellationToken).ConfigureAwait(false);
      File.Move(temporary, path, overwrite: true);
    }
    finally
    {
      File.Delete(temporary);
    }
  }

  protected override async Task<BlobPutResult> WriteAsync(string key, Stream contentStream, BlobPutPolicy blobPutPolicy, CancellationToken cancellationToken)
  {
    string path = Path.Combine(Root, key);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    string temporary = $"{path}.{Guid.NewGuid():N}";
    try
    {
      await using FileStream fileStream = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
      return await BlobUpload.WriteAsync(key, contentStream, blobPutPolicy, TimeProvider, PublishAsync, cancellationToken,
        (chunk, writeCancellationToken) => fileStream.WriteAsync(chunk, writeCancellationToken).AsTask()).ConfigureAwait(false);

      async Task<bool> PublishAsync(byte[] _, CancellationToken writeCancellationToken)
      {
        await fileStream.FlushAsync(writeCancellationToken).ConfigureAwait(false);
        RandomAccess.FlushToDisk(fileStream.SafeFileHandle);
        await fileStream.DisposeAsync().ConfigureAwait(false);
        writeCancellationToken.ThrowIfCancellationRequested();
        try
        {
          File.Move(temporary, path);
          return true;
        }
        catch (IOException) when (File.Exists(path))
        {
          return false;
        }
      }
    }
    finally
    {
      File.Delete(temporary);
    }
  }
}
