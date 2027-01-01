#region Purpose
// The server's statement that these sniffed bytes were written under this key.
#endregion

#region Design
// ContentType is the type the signature accepted. Length is the byte count. Sha256Hex is
// lowercase SHA-256 of those bytes. The key is write-once, so a later reader of this receipt
// is reading this write. Delete removes the bytes and retires the key. A later put does not
// reuse it. WrittenAt is the store's clock, not the client's.
#endregion

namespace TimeWarp.Architecture.Blobs;

public sealed record BlobReceipt(
  string StorageKey,
  string ContentType,
  long Length,
  string Sha256Hex,
  DateTimeOffset WrittenAt);
