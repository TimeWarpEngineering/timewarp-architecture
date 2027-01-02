#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-infrastructure/web-infrastructure.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Proves the memory blob store sniffs before it writes, refuses a default name, retires a deleted name, and limits each read to the cap.
#endregion

#region Design
// The signature accepts only the PNG prefix used here. A scanner that throws is ScanFailed.
// CountingStream is not seekable and records the largest count a read was asked to fill.
// The class is internal so the Jaribu underscores are not public identifiers.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Blobs
{
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using System.Net;
using Shouldly;
using System.Security.Cryptography;
using static TimeWarp.Jaribu.TestRunner;

internal class MemoryBlobStore_Given_
{
  private static readonly DateTimeOffset WrittenAt = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<MemoryBlobStore_Given_>();

  public static async Task FileStore_Should_PublishOnlyAcceptedBytesAndKeepTombstonesAcrossRestarts()
  {
    DirectoryInfo directoryInfo = Directory.CreateTempSubdirectory();
    try
    {
      FileBlobStore fileBlobStore = new("feedback", System.TimeProvider.System, directoryInfo.FullName);
      var blobName = BlobName.Create("owner", "file");
      byte[] png = [0x89, 0x50, 0x4E, 0x47];
      await Should.ThrowAsync<ArgumentException>(() => fileBlobStore.ExistsAsync(default));
      BlobPutPolicy blobPutPolicy = new(4, "image/png", Png, new VisibilityScanner(fileBlobStore, blobName));
      (await fileBlobStore.PutAsync(blobName, new MemoryStream(png), blobPutPolicy))
        .ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.ScanRejected);
      Directory.EnumerateFiles(directoryInfo.FullName, "*", SearchOption.AllDirectories).ShouldBeEmpty();
      (await fileBlobStore.PutAsync(blobName, new MemoryStream(png), PngPolicy(4))).ShouldBeOfType<BlobPutResult.Accepted>();
      (await fileBlobStore.PutAsync(blobName, new MemoryStream(png), PngPolicy(4)))
        .ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.AlreadyExists);
      await fileBlobStore.DeleteAsync(blobName);
      FileBlobStore restartedFileBlobStore = new("feedback", System.TimeProvider.System, directoryInfo.FullName);
      (await restartedFileBlobStore.OpenReadAsync(blobName)).ShouldBeNull();
      (await restartedFileBlobStore.PutAsync(blobName, new MemoryStream(png), PngPolicy(4)))
        .ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.AlreadyExists);

      var legacyBlobName = BlobName.Create($"{Guid.NewGuid():N}", $"{Guid.NewGuid():N}");
      Directory.CreateDirectory(Path.Combine(directoryInfo.FullName, legacyBlobName.Scope));
      await File.WriteAllBytesAsync(Path.Combine(directoryInfo.FullName, legacyBlobName.Scope, legacyBlobName.Name), png);
      (await fileBlobStore.ExistsAsync(legacyBlobName)).ShouldBeTrue();
      await fileBlobStore.DeleteAsync(legacyBlobName);
      (await fileBlobStore.PutAsync(legacyBlobName, new MemoryStream(png), PngPolicy(4)))
        .ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.AlreadyExists);
    }
    finally
    {
      directoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Azure_Should_StagePrivatelyCommitConditionallyAndRetire()
  {
    using BlobHandler blobHandler = new();
    using HttpClientTransport httpClientTransport = new(blobHandler);
    BlobClientOptions blobClientOptions = new() { Transport = httpClientTransport };
    BlobContainerClient blobContainerClient = new(new Uri("https://account.example/attachments"), blobClientOptions);
    AzureBlobStore azureBlobStore = new("feedback", System.TimeProvider.System, blobContainerClient);
    var blobName = BlobName.Create("owner", "file");
    byte[] png = new byte[5 * 1024 * 1024];
    new byte[] { 0x89, 0x50, 0x4E, 0x47 }.CopyTo(png, 0);
    (await azureBlobStore.ExistsAsync(blobName)).ShouldBeFalse();
    (await azureBlobStore.PutAsync(blobName, new MemoryStream([1]), PngPolicy(4)))
      .ShouldBe(new BlobPutResult.Rejected(BlobPutRejection.SignatureMismatch));
    (await azureBlobStore.PutAsync(blobName, new MemoryStream(png),
      new BlobPutPolicy(png.Length, "image/png", Png, new VisibilityScanner(azureBlobStore, blobName))))
      .ShouldBe(new BlobPutResult.Rejected(BlobPutRejection.ScanRejected));
    blobHandler.Commits.ShouldBe(0);
    int staged = blobHandler.Blocks;
    (await azureBlobStore.PutAsync(blobName, new MemoryStream(png), PngPolicy(png.Length))).ShouldBeOfType<BlobPutResult.Accepted>();
    (blobHandler.Blocks - staged).ShouldBe(2);
    blobHandler.Commits.ShouldBe(1);
    (await azureBlobStore.ExistsAsync(blobName)).ShouldBeTrue();
    (await azureBlobStore.PutAsync(blobName, new MemoryStream(png), PngPolicy(png.Length)))
      .ShouldBe(new BlobPutResult.Rejected(BlobPutRejection.AlreadyExists));
    await azureBlobStore.DeleteAsync(blobName);
    blobHandler.Length.ShouldBe(0);
    (await azureBlobStore.OpenReadAsync(blobName)).ShouldBeNull();
    (await azureBlobStore.PutAsync(blobName, new MemoryStream(png), PngPolicy(png.Length)))
      .ShouldBe(new BlobPutResult.Rejected(BlobPutRejection.AlreadyExists));
    blobHandler.Containers.ShouldBe(1);
  }

  private sealed class BlobHandler : HttpMessageHandler
  {
    private readonly Dictionary<string, long> Staged = [];

    public int Containers { get; private set; }
    public int Blocks { get; private set; }
    public int Commits { get; private set; }
    public long? Length { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      string query = request.RequestUri!.Query;
      if (request.Method == HttpMethod.Head)
      {
        if (Length is null)
        {
          return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        HttpResponseMessage propertiesHttpResponseMessage = new(HttpStatusCode.OK) { Content = new ByteArrayContent([]) };
        propertiesHttpResponseMessage.Content.Headers.ContentLength = Length;
        return propertiesHttpResponseMessage;
      }

      request.Method.ShouldBe(HttpMethod.Put);
      if (query.Contains("restype=container", StringComparison.Ordinal))
      {
        Containers++;
      }
      else if (query.Contains("comp=blocklist", StringComparison.Ordinal))
      {
        request.Headers.IfNoneMatch.Single().Tag.ShouldBe("*");
        Commits++;
        if (Length is not null)
        {
          HttpResponseMessage conflictHttpResponseMessage = new(Length == 0 ? HttpStatusCode.PreconditionFailed : HttpStatusCode.Conflict);
          conflictHttpResponseMessage.Headers.Add("x-ms-error-code", Length == 0 ? "ConditionNotMet" : "BlobAlreadyExists");
          return conflictHttpResponseMessage;
        }

        string xml = await request.Content!.ReadAsStringAsync(cancellationToken);
        Length = System.Xml.Linq.XDocument.Parse(xml).Descendants("Latest").Sum(xElement => Staged[xElement.Value]);
        Length.ShouldBe(5 * 1024 * 1024);
      }
      else if (query.Contains("comp=block", StringComparison.Ordinal))
      {
        string id = System.Web.HttpUtility.ParseQueryString(query)["blockid"]!;
        Staged.Add(id, (await request.Content!.ReadAsByteArrayAsync(cancellationToken)).LongLength);
        Blocks++;
      }
      else
      {
        Length = (await request.Content!.ReadAsByteArrayAsync(cancellationToken)).LongLength;
      }

      return new HttpResponseMessage(HttpStatusCode.Created);
    }
  }

  private sealed class VisibilityScanner(IBlobStore blobStore, BlobName blobName) : IBlobContentScanner
  {
    public async ValueTask<bool> AcceptAsync(ReadOnlyMemory<byte> content, CancellationToken cancellationToken) =>
      await blobStore.ExistsAsync(blobName, cancellationToken);
  }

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
    BlobPutPolicy canceledBlobPutPolicy = new(8, "image/png", Png, new CancelingScanner());
    await Should.ThrowAsync<OperationCanceledException>(() =>
      memoryBlobStore.PutAsync(blobName, new MemoryStream(png), canceledBlobPutPolicy));
    (await memoryBlobStore.ExistsAsync(blobName)).ShouldBeFalse();
  }

  private sealed class CancelingScanner : IBlobContentScanner
  {
    public ValueTask<bool> AcceptAsync(ReadOnlyMemory<byte> content, CancellationToken cancellationToken) =>
      throw new OperationCanceledException(cancellationToken);
  }

  public static async Task DefaultName_Should_BeRejectedByPutReadExistsAndDelete()
  {
    MemoryBlobStore memoryBlobStore = NewStore();
    BlobName blobName = default;
    await Should.ThrowAsync<ArgumentException>(
      () => memoryBlobStore.PutAsync(blobName, new MemoryStream([1, 2, 3, 4]), PngPolicy(8)));
    await Should.ThrowAsync<ArgumentException>(() => memoryBlobStore.OpenReadAsync(blobName));
    await Should.ThrowAsync<ArgumentException>(() => memoryBlobStore.ExistsAsync(blobName));
    await Should.ThrowAsync<ArgumentException>(() => memoryBlobStore.DeleteAsync(blobName));
  }

  public static async Task DeletedName_Should_RejectALaterPutOfDifferentBytes()
  {
    MemoryBlobStore memoryBlobStore = NewStore();
    var blobName = BlobName.Create("owner", "file");
    byte[] first = [0x89, 0x50, 0x4E, 0x47, 1];
    byte[] second = [0x89, 0x50, 0x4E, 0x47, 2];
    BlobPutResult firstBlobPutResult = await memoryBlobStore.PutAsync(blobName, new MemoryStream(first), PngPolicy(8));
    firstBlobPutResult.ShouldBeOfType<BlobPutResult.Accepted>();
    await memoryBlobStore.DeleteAsync(blobName);
    (await memoryBlobStore.ExistsAsync(blobName)).ShouldBeFalse();
    (await memoryBlobStore.OpenReadAsync(blobName)).ShouldBeNull();
    BlobPutResult replacementBlobPutResult = await memoryBlobStore.PutAsync(blobName, new MemoryStream(second), PngPolicy(8));
    replacementBlobPutResult.ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.AlreadyExists);
    (await memoryBlobStore.OpenReadAsync(blobName)).ShouldBeNull();
  }

  public static async Task BoundedRead_Should_AskOnlyForTheAllowancePlusOne()
  {
    MemoryBlobStore memoryBlobStore = NewStore();
    var exactBlobName = BlobName.Create("owner", "exact");
    byte[] exactPng = [0x89, 0x50, 0x4E, 0x47];
    await using CountingStream exactCountingStream = new(exactPng);
    exactCountingStream.CanSeek.ShouldBeFalse();
    BlobPutResult exactBlobPutResult = await memoryBlobStore.PutAsync(exactBlobName, exactCountingStream, PngPolicy(4));
    BlobPutResult.Accepted accepted = exactBlobPutResult.ShouldBeOfType<BlobPutResult.Accepted>();
    accepted.BlobReceipt.Length.ShouldBe(exactPng.Length);
    exactCountingStream.MaxCount.ShouldBeLessThanOrEqualTo(5);
    exactCountingStream.MaxCount.ShouldBeGreaterThan(0);
    await using Stream? contentStream = await memoryBlobStore.OpenReadAsync(exactBlobName);
    contentStream.ShouldNotBeNull();
    byte[] roundTrip = new byte[exactPng.Length];
    int count = await contentStream.ReadAsync(roundTrip);
    count.ShouldBe(exactPng.Length);
    roundTrip.ShouldBe(exactPng);

    var overBlobName = BlobName.Create("owner", "over");
    byte[] overPng = [0x89, 0x50, 0x4E, 0x47, 9];
    await using CountingStream overCountingStream = new(overPng);
    overCountingStream.CanSeek.ShouldBeFalse();
    BlobPutResult overBlobPutResult = await memoryBlobStore.PutAsync(overBlobName, overCountingStream, PngPolicy(4));
    overBlobPutResult.ShouldBeOfType<BlobPutResult.Rejected>().BlobPutRejection.ShouldBe(BlobPutRejection.TooLarge);
    overCountingStream.MaxCount.ShouldBeLessThanOrEqualTo(5);
    (await memoryBlobStore.ExistsAsync(overBlobName)).ShouldBeFalse();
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

  private sealed class CountingStream : Stream
  {
    private readonly byte[] Payload;

    private int Offset;

    public CountingStream(byte[] payload)
    {
      Payload = payload;
    }

    public int MaxCount { get; private set; }

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
      get => throw new NotSupportedException();
      set => throw new NotSupportedException();
    }

    public override void Flush()
    {
    }

    public override int Read(byte[] buffer, int offset, int count) => ReadInto(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer) => ReadInto(buffer);

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
      cancellationToken.ThrowIfCancellationRequested();
      return new ValueTask<int>(ReadInto(buffer.Span));
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    private int ReadInto(Span<byte> buffer)
    {
      MaxCount = Math.Max(MaxCount, buffer.Length);
      int available = Payload.Length - Offset;
      int take = Math.Min(buffer.Length, available);
      Payload.AsSpan(Offset, take).CopyTo(buffer);
      Offset += take;
      return take;
    }
  }
}
}
