#region Purpose
// The size, claimed type, signature rule, and optional scan a put must pass.
#endregion

#region Design
// The claimed type is a claim. Match decides from the bytes. A null scanner is not a scan,
// and a scanner that throws fails the put closed. text/csv uses the same plain-text rule as
// text/plain: no NUL, and no html, script, or svg prefix. The caller supplies that rule.
// CsvFormula does not inspect bytes.
#endregion

namespace TimeWarp.Architecture.Blobs;

public delegate bool BlobSignatureMatch(string claimedContentType, ReadOnlySpan<byte> content);

public interface IBlobContentScanner
{
  ValueTask<bool> AcceptAsync(ReadOnlyMemory<byte> content, CancellationToken cancellationToken);
}

public sealed class BlobPutPolicy
{
  public BlobPutPolicy(
    long maxBytes,
    string claimedContentType,
    BlobSignatureMatch blobSignatureMatch,
    IBlobContentScanner? blobContentScanner = null)
  {
    if (maxBytes <= 0)
    {
      throw new ArgumentOutOfRangeException(nameof(maxBytes), "Max bytes must be positive.");
    }

    ArgumentException.ThrowIfNullOrWhiteSpace(claimedContentType);
    ArgumentNullException.ThrowIfNull(blobSignatureMatch);
    MaxBytes = maxBytes;
    ClaimedContentType = claimedContentType;
    BlobSignatureMatch = blobSignatureMatch;
    BlobContentScanner = blobContentScanner;
  }

  public long MaxBytes { get; }

  public string ClaimedContentType { get; }

  public BlobSignatureMatch BlobSignatureMatch { get; }

  public IBlobContentScanner? BlobContentScanner { get; }
}
