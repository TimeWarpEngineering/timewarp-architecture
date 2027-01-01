#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Proves the memory blob store sniffs before it writes and refuses a second put of the same name.
#endregion

#region Design
// The signature accepts only the PNG prefix used here. A scanner that throws is ScanFailed.
// The class is internal so the Jaribu underscores are not public identifiers.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Blobs
{
using Shouldly;
using System.Security.Cryptography;
using static TimeWarp.Jaribu.TestRunner;

internal class MemoryBlobStore_Given_
{
  private static readonly DateTimeOffset WrittenAt = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MemoryBlobStore_Given_>();

  public static async Task MatchingPng_Should_RoundTripAndRejectASecondPut()
  {
    MemoryBlobStore memoryBlobStore = NewStore();
    var blobName = BlobName.Create("owner", "file");
    byte[] png = [0x89, 0x50, 0x4E, 0x47, 1, 2, 3];
    BlobPutResult firstBlobPutResult = await memoryBlobStore.PutAsync(blobName, new MemoryStream(png), PngPolicy(8));
    BlobPutResult.Accepted accepted = firstBlobPutResult.ShouldBeOfType<BlobPutResult.Accepted>();
    accepted.BlobReceipt.StorageKey.ShouldBe("feedback/owner/file");
    accepted.BlobReceipt.Length.ShouldBe(png.Length);
    accepted.BlobReceipt.ContentType.ShouldBe("image/png");
    accepted.BlobReceipt.Sha256Hex.ShouldBe(Convert.ToHexStringLower(SHA256.HashData(png)));
    accepted.BlobReceipt.WrittenAt.ShouldBe(WrittenAt);
    await using Stream? contentStream = await memoryBlobStore.OpenReadAsync(blobName);
    contentStream.ShouldNotBeNull();
    byte[] roundTrip = new byte[png.Length];
    int count = await contentStream.ReadAsync(roundTrip);
    count.ShouldBe(png.Length);
    roundTrip.ShouldBe(png);
    BlobPutResult secondBlobPutResult = await memoryBlobStore.PutAsync(blobName, new MemoryStream(png), PngPolicy(8));
    secondBlobPutResult.ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.AlreadyExists);
    (await memoryBlobStore.ExistsAsync(blobName)).ShouldBeTrue();
  }

  public static async Task MismatchedOrEmptyOrHuge_Should_WriteNothing()
  {
    MemoryBlobStore memoryBlobStore = NewStore();
    var blobName = BlobName.Create("owner", "file");
    BlobPutResult mismatchBlobPutResult = await memoryBlobStore.PutAsync(blobName, new MemoryStream([1, 2, 3, 4]), PngPolicy(8));
    mismatchBlobPutResult.ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.SignatureMismatch);
    BlobPutResult emptyBlobPutResult = await memoryBlobStore.PutAsync(blobName, new MemoryStream([]), PngPolicy(8));
    emptyBlobPutResult.ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.Empty);
    BlobPutResult tooLargeBlobPutResult = await memoryBlobStore.PutAsync(blobName, new MemoryStream([0x89, 0x50, 0x4E, 0x47, 9]), PngPolicy(4));
    tooLargeBlobPutResult.ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.TooLarge);
    (await memoryBlobStore.ExistsAsync(blobName)).ShouldBeFalse();
  }

  public static async Task Scanner_Should_FailClosed()
  {
    MemoryBlobStore memoryBlobStore = NewStore();
    var blobName = BlobName.Create("owner", "file");
    byte[] png = [0x89, 0x50, 0x4E, 0x47];
    BlobPutPolicy rejectedBlobPutPolicy = new(8, "image/png", Png, new FixedScanner(false));
    BlobPutResult rejectedBlobPutResult = await memoryBlobStore.PutAsync(blobName, new MemoryStream(png), rejectedBlobPutPolicy);
    rejectedBlobPutResult.ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.ScanRejected);
    BlobPutPolicy throwingBlobPutPolicy = new(8, "image/png", Png, new ThrowingScanner());
    BlobPutResult failedBlobPutResult = await memoryBlobStore.PutAsync(blobName, new MemoryStream(png), throwingBlobPutPolicy);
    failedBlobPutResult.ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.ScanFailed);
    (await memoryBlobStore.ExistsAsync(blobName)).ShouldBeFalse();
  }

  private static MemoryBlobStore NewStore() => new("feedback", new FixedClock());

  private static BlobPutPolicy PngPolicy(long maxBytes) => new(maxBytes, "image/png", Png);

  private static bool Png(string claimedContentType, ReadOnlySpan<byte> content) =>
    claimedContentType == "image/png"
    && content.Length >= 4
    && content[0] == 0x89
    && content[1] == 0x50
    && content[2] == 0x4E
    && content[3] == 0x47;

  private sealed class FixedClock : TimeProvider
  {
    public override DateTimeOffset GetUtcNow() => WrittenAt;
  }

  private sealed class FixedScanner(bool accepted) : IBlobContentScanner
  {
    public ValueTask<bool> AcceptAsync(ReadOnlyMemory<byte> content, CancellationToken cancellationToken) =>
      new(accepted);
  }

  private sealed class ThrowingScanner : IBlobContentScanner
  {
    public ValueTask<bool> AcceptAsync(ReadOnlyMemory<byte> content, CancellationToken cancellationToken) =>
      throw new InvalidOperationException("scanner broke");
  }
}
}
