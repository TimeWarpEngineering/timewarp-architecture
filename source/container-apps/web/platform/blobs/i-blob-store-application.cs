#region Purpose
// Slice-scoped port for proxied blob bytes.
#endregion

#region Design
// One store instance is bound to one slice token and prefixes every key. Put is create-only
// and returns a receipt only after the signature, the optional scan, and the hash succeed.
// A default BlobName is rejected before the key is built. Delete retires the name, and a
// later put of that name is AlreadyExists on every adapter, so a receipt never names a
// different body. There is no presigned upload on this port. Azure, filesystem, and Postgres
// adapters are selected by the host module. Memory is an explicit provider, never the
// fallback in front of durable blob rows. Two configured providers fail closed. Switching
// provider while objects exist refuses startup until those objects have been copied.
#endregion

namespace TimeWarp.Architecture.Blobs;

public interface IBlobStore
{
  string Slice { get; }

  Task<BlobPutResult> PutAsync(
    BlobName blobName,
    Stream contentStream,
    BlobPutPolicy blobPutPolicy,
    CancellationToken cancellationToken = default);

  Task<Stream?> OpenReadAsync(BlobName blobName, CancellationToken cancellationToken = default);

  Task<bool> ExistsAsync(BlobName blobName, CancellationToken cancellationToken = default);

  Task DeleteAsync(BlobName blobName, CancellationToken cancellationToken = default);
}
