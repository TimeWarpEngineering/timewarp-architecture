#region Purpose
// Stage uniquely named private blocks and publish only this upload's list, create-only.
#endregion

namespace TimeWarp.Architecture.Blobs;

public sealed class AzureBlobStore(string slice, TimeProvider timeProvider, BlobContainerClient blobContainerClient)
  : DurableBlobStore(slice, timeProvider)
{
  private readonly Lock ContainerLock = new();
  private Task? ContainerCreation;

  public override string StoreIdentity => $"azure:{blobContainerClient.Uri.GetLeftPart(UriPartial.Path)}";

  protected override async Task<long?> LengthAsync(string key, CancellationToken cancellationToken)
  {
    try
    {
      return (await blobContainerClient.GetBlobClient(key).GetPropertiesAsync(cancellationToken: cancellationToken)
        .ConfigureAwait(false)).Value.ContentLength;
    }
    catch (Azure.RequestFailedException requestFailedException) when (requestFailedException.Status == 404)
    {
      return null;
    }
  }

  protected override async Task<Stream?> ReadAsync(string key, CancellationToken cancellationToken) =>
    await blobContainerClient.GetBlobClient(key).OpenReadAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

  protected override async Task RetireAsync(string key, CancellationToken cancellationToken) =>
    await blobContainerClient.GetBlobClient(key).UploadAsync(BinaryData.Empty, overwrite: true, cancellationToken).ConfigureAwait(false);

  protected override async Task<BlobPutResult> WriteAsync(string key, Stream contentStream, BlobPutPolicy blobPutPolicy, CancellationToken cancellationToken)
  {
    Task creation;
    lock (ContainerLock)
    {
      if (ContainerCreation is null or { IsFaulted: true } or { IsCanceled: true })
      {
        ContainerCreation = blobContainerClient.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: CancellationToken.None);
      }

      creation = ContainerCreation;
    }

    await creation.WaitAsync(cancellationToken).ConfigureAwait(false);
    BlockBlobClient blockBlobClient = blobContainerClient.GetBlockBlobClient(key);
    List<string> blocks = [];
    return await BlobUpload.WriteAsync(key, contentStream, blobPutPolicy, TimeProvider, PublishAsync, cancellationToken, StageAsync, bufferSize: 4 * 1024 * 1024)
      .ConfigureAwait(false);

    async Task StageAsync(ReadOnlyMemory<byte> chunk, CancellationToken writeCancellationToken)
    {
      string id = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
      await using var memoryStream = new BinaryData(chunk).ToStream();
      await blockBlobClient.StageBlockAsync(id, memoryStream, cancellationToken: writeCancellationToken).ConfigureAwait(false);
      blocks.Add(id);
    }

    async Task<bool> PublishAsync(byte[] _, CancellationToken writeCancellationToken)
    {
      CommitBlockListOptions commitBlockListOptions = new()
      {
        Conditions = new BlobRequestConditions { IfNoneMatch = Azure.ETag.All },
        HttpHeaders = new BlobHttpHeaders { ContentType = blobPutPolicy.ClaimedContentType },
      };
      try
      {
        await blockBlobClient.CommitBlockListAsync(blocks, commitBlockListOptions, writeCancellationToken).ConfigureAwait(false);
        return true;
      }
      catch (Azure.RequestFailedException requestFailedException) when (requestFailedException.Status == 412 || requestFailedException.ErrorCode == "BlobAlreadyExists")
      {
        return false;
      }
    }
  }
}
