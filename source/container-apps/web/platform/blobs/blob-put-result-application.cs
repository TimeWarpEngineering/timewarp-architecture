#region Purpose
// The outcome of one proxied blob put.
#endregion

#region Design
// A rejection writes nothing and returns no receipt. AlreadyExists keeps the first write.
// The feature maps Empty, TooLarge, and SignatureMismatch to its own status codes.
#endregion

namespace TimeWarp.Architecture.Blobs;

public abstract record BlobPutResult
{
  private BlobPutResult()
  {
  }

  public sealed record Accepted(BlobReceipt BlobReceipt) : BlobPutResult;

  public sealed record Rejected(BlobPutRejection BlobPutRejection) : BlobPutResult;
}

public enum BlobPutRejection
{
  Empty,
  TooLarge,
  SignatureMismatch,
  AlreadyExists,
  ScanRejected,
  ScanFailed,
}
