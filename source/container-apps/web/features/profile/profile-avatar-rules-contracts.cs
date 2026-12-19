#region Purpose
// Shared size, format, and dimension rules for a custom profile avatar, plus the pure C# checker.
#endregion

#region Design
// One definition feeds the browser, the server, and the copyable prompt, so those three cannot
// drift. The checker reads magic bytes only: a claimed content type or a file extension is never
// an input. PNG, JPEG, and WebP are the whole allow-list. SVG and HTML are active content, and
// GIF is a different raster container; all three are named in the refusal.
// Dimensions come from the header. There is no decode and no third-party imaging library, so the
// same code runs in Blazor WASM. A file that fails is refused whole. Nothing is resized or
// re-encoded. PNG does not require the IHDR CRC: the dimensions sit in the first 24 bytes, and a
// later CRC failure is not a dimension failure. JPEG walks markers with a bounds-checked length
// and accepts the SOF range the format uses for frame headers (baseline, progressive, and the
// differential and lossless SOF numbers), skipping DHT and DAC. WebP reads the first VP8, VP8L,
// or VP8X chunk and ignores the RIFF size field, which writers do not always keep equal to the
// file length. A non-keyframe VP8 frame has no display size.
// The prompt and every refusal interpolate these constants: SizeLimitPhrase is the KB spelling
// of MaxBytes and AllowedFormatsPhrase is built from AllowedFormats, so no detail string names a
// limit by hand. The prompt tells the recipient to strip EXIF, camera, and GPS metadata. The served URL is root-relative so an
// img on /Profile does not resolve under that page.
// UploadTransportContentTypes is the HTTP accept list, not the image allow-list. GIF, SVG,
// octet-stream, text/plain, and HTML are accepted as transport so those bodies reach the checker
// and come back as a problem. application/json is omitted: OpenApiBinaryContent refuses that
// media type on an IFileUploadRequest, and the client sends the raw bytes.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

public static class ProfileAvatarRules
{
  public const int MaxBytes = 256 * 1024;

  public const int MinEdge = 128;

  public const int MaxEdge = 512;

  public const int RecommendedEdge = 512;

  public const int HashHexLength = ProfileAvatarLimits.HashHexLength;

  public const int ContentTypeMaxLength = ProfileAvatarLimits.ContentTypeMaxLength;

  public const string Png = "image/png";

  public const string Jpeg = "image/jpeg";

  public const string Webp = "image/webp";

  public static readonly ProfileAvatarFormat[] AllowedFormats =
  [
    new("PNG", Png),
    new("JPEG", Jpeg),
    new("WebP", Webp),
  ];

  public static readonly string[] AllowedContentTypes =
    [.. AllowedFormats.Select(profileAvatarFormat => profileAvatarFormat.ContentType)];

  public static int MaxKilobytes => MaxBytes / 1024;

  public static string SizeLimitPhrase => $"{MaxKilobytes} KB";

  public static string AllowedFormatsPhrase =>
    JoinWithOr([.. AllowedFormats.Select(profileAvatarFormat => profileAvatarFormat.Name)]);

  public static string AllowedFormatsWithContentTypesPhrase =>
    JoinWithOr(
      [.. AllowedFormats.Select(profileAvatarFormat => $"{profileAvatarFormat.Name} ({profileAvatarFormat.ContentType})")]);

  public static readonly string[] UploadTransportContentTypes =
  [
    Png,
    Jpeg,
    Webp,
    "image/gif",
    "image/svg+xml",
    "application/octet-stream",
    "text/plain",
    "text/html",
  ];

  public static string EmptyDetail => "The file is empty.";

  public static string TooLargeDetail(long byteCount) =>
    $"The file is {byteCount} bytes, which is over the {MaxBytes}-byte ({SizeLimitPhrase}) limit.";

  public static string TooLargeAtLeastDetail(long byteCount) =>
    $"The file is at least {byteCount} bytes, which is over the {MaxBytes}-byte ({SizeLimitPhrase}) limit.";

  public static string GifDetail =>
    $"The file is a GIF image (image/gif). Only {AllowedFormatsPhrase} is accepted.";

  public static string SvgDetail =>
    $"The file is an SVG image. SVG is not accepted. Only {AllowedFormatsPhrase} is accepted.";

  public static string HtmlDetail =>
    $"The file looks like HTML. Only {AllowedFormatsPhrase} is accepted.";

  public static string UnrecognizedDetail =>
    $"The file is not a {AllowedFormatsPhrase} image.";

  public static string TruncatedDetail =>
    "The image header is truncated or corrupt, so its dimensions could not be read.";

  public static string NotSquareDetail(uint width, uint height) =>
    $"The image is {width}×{height} pixels. It must be square (width equal to height, 1:1).";

  public static string OutOfRangeDetail(uint width, uint height) =>
    $"The image is {width}×{height} pixels. Each side must be at least {MinEdge} and at most {MaxEdge} pixels.";

  public static string RequirementsSummary =>
    $"{AllowedFormatsPhrase}. Square (1:1), {MinEdge}–{MaxEdge} px, {SizeLimitPhrase} max.";

  public static string BuildAgentPrompt() =>
    $"""
    Create a square profile avatar image.

    Accepted formats: {AllowedFormatsWithContentTypesPhrase}. Do not use SVG.

    Recommended size is {RecommendedEdge}×{RecommendedEdge} pixels. The image must be square (width equal to height, 1:1). Each side must be at least {MinEdge} and at most {MaxEdge} pixels.

    Maximum file size is {SizeLimitPhrase} ({MaxBytes} bytes).

    Strip all EXIF, camera, and GPS metadata before exporting.

    Composition: the avatar is cropped to a circle. Keep the subject centered with a safe outer margin. Use strong contrast on both light and dark themes. Avoid tiny text.
    """;

  private static string JoinWithOr(string[] names) =>
    names.Length switch
    {
      0 => "",
      1 => names[0],
      2 => $"{names[0]} or {names[1]}",
      _ => $"{string.Join(", ", names[..^1])}, or {names[^1]}",
    };
}

public readonly record struct ProfileAvatarFormat(string Name, string ContentType);

public static class ProfileAvatarUrls
{
  public const string Route = "api/users/current/profile/avatar";

  public static string ForHash(string hash) =>
    "/" + Route + "?v=" + Uri.EscapeDataString(hash);
}

public enum ProfileAvatarFailureKind
{
  Empty,
  TooLarge,
  Format,
  Dimensions,
  Truncated,
}

public readonly record struct ProfileAvatarFailure(
  ProfileAvatarFailureKind ProfileAvatarFailureKind,
  string Detail);

public readonly record struct ProfileAvatarVerdict(string ContentType, int Width, int Height);

public static class ProfileAvatarValidator
{
  public static OneOf<ProfileAvatarVerdict, ProfileAvatarFailure> Inspect(ReadOnlySpan<byte> body)
  {
    if (body.IsEmpty)
    {
      return new ProfileAvatarFailure(ProfileAvatarFailureKind.Empty, ProfileAvatarRules.EmptyDetail);
    }

    if (body.Length > ProfileAvatarRules.MaxBytes)
    {
      return new ProfileAvatarFailure(
        ProfileAvatarFailureKind.TooLarge,
        ProfileAvatarRules.TooLargeDetail(body.Length));
    }

    if (IsPng(body))
    {
      return Finish(ProfileAvatarRules.Png, ReadPng(body));
    }

    if (IsJpeg(body))
    {
      return Finish(ProfileAvatarRules.Jpeg, ReadJpeg(body));
    }

    if (IsWebp(body))
    {
      return Finish(ProfileAvatarRules.Webp, ReadWebp(body));
    }

    if (IsGif(body))
    {
      return new ProfileAvatarFailure(ProfileAvatarFailureKind.Format, ProfileAvatarRules.GifDetail);
    }

    string prefix = PrefixText(body);
    string trimmed = prefix.TrimStart();
    if (trimmed.Contains("<svg", StringComparison.OrdinalIgnoreCase))
    {
      return new ProfileAvatarFailure(ProfileAvatarFailureKind.Format, ProfileAvatarRules.SvgDetail);
    }

    if (trimmed.StartsWith("<html", StringComparison.OrdinalIgnoreCase)
      || trimmed.StartsWith("<!doctype html", StringComparison.OrdinalIgnoreCase))
    {
      return new ProfileAvatarFailure(ProfileAvatarFailureKind.Format, ProfileAvatarRules.HtmlDetail);
    }

    return new ProfileAvatarFailure(ProfileAvatarFailureKind.Format, ProfileAvatarRules.UnrecognizedDetail);
  }

  private static OneOf<ProfileAvatarVerdict, ProfileAvatarFailure> Finish(
    string contentType,
    HeaderRead headerRead)
  {
    if (!headerRead.Ok)
    {
      return new ProfileAvatarFailure(ProfileAvatarFailureKind.Truncated, ProfileAvatarRules.TruncatedDetail);
    }

    if (headerRead.Width != headerRead.Height)
    {
      return new ProfileAvatarFailure(
        ProfileAvatarFailureKind.Dimensions,
        ProfileAvatarRules.NotSquareDetail(headerRead.Width, headerRead.Height));
    }

    if (headerRead.Width < ProfileAvatarRules.MinEdge || headerRead.Width > ProfileAvatarRules.MaxEdge)
    {
      return new ProfileAvatarFailure(
        ProfileAvatarFailureKind.Dimensions,
        ProfileAvatarRules.OutOfRangeDetail(headerRead.Width, headerRead.Height));
    }

    return new ProfileAvatarVerdict(contentType, (int)headerRead.Width, (int)headerRead.Height);
  }

  private static bool IsPng(ReadOnlySpan<byte> body) =>
    body.Length >= 8
    && body[0] == 0x89
    && body[1] == 0x50
    && body[2] == 0x4E
    && body[3] == 0x47
    && body[4] == 0x0D
    && body[5] == 0x0A
    && body[6] == 0x1A
    && body[7] == 0x0A;

  private static bool IsJpeg(ReadOnlySpan<byte> body) =>
    body.Length >= 3 && body[0] == 0xFF && body[1] == 0xD8 && body[2] == 0xFF;

  private static bool IsWebp(ReadOnlySpan<byte> body) =>
    body.Length >= 12
    && body[0] == (byte)'R'
    && body[1] == (byte)'I'
    && body[2] == (byte)'F'
    && body[3] == (byte)'F'
    && body[8] == (byte)'W'
    && body[9] == (byte)'E'
    && body[10] == (byte)'B'
    && body[11] == (byte)'P';

  private static bool IsGif(ReadOnlySpan<byte> body) =>
    body.Length >= 6
    && body[0] == (byte)'G'
    && body[1] == (byte)'I'
    && body[2] == (byte)'F'
    && body[3] == (byte)'8'
    && (body[4] == (byte)'7' || body[4] == (byte)'9')
    && body[5] == (byte)'a';

  private static HeaderRead ReadPng(ReadOnlySpan<byte> body)
  {
    if (body.Length < 24)
    {
      return HeaderRead.Truncated();
    }

    uint chunkLength = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(body[8..12]);
    if (chunkLength < 8
      || body[12] != (byte)'I'
      || body[13] != (byte)'H'
      || body[14] != (byte)'D'
      || body[15] != (byte)'R')
    {
      return HeaderRead.Truncated();
    }

    uint width = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(body[16..20]);
    uint height = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(body[20..24]);
    return HeaderRead.Found(width, height);
  }

  private static HeaderRead ReadJpeg(ReadOnlySpan<byte> body)
  {
    int index = 2;
    while (index < body.Length)
    {
      if (body[index] != 0xFF)
      {
        return HeaderRead.Truncated();
      }

      index++;
      while (index < body.Length && body[index] == 0xFF)
      {
        index++;
      }

      if (index >= body.Length)
      {
        return HeaderRead.Truncated();
      }

      byte marker = body[index];
      index++;
      if (marker == 0xD9)
      {
        return HeaderRead.Truncated();
      }

      if (marker == 0x01 || marker == 0xD8 || marker is >= 0xD0 and <= 0xD7)
      {
        continue;
      }

      if (marker < 0xC0)
      {
        return HeaderRead.Truncated();
      }

      if (index + 2 > body.Length)
      {
        return HeaderRead.Truncated();
      }

      int segmentLength = (body[index] << 8) | body[index + 1];
      if (segmentLength < 2 || index + segmentLength > body.Length)
      {
        return HeaderRead.Truncated();
      }

      if (IsSof(marker))
      {
        if (segmentLength < 7)
        {
          return HeaderRead.Truncated();
        }

        uint height = (uint)((body[index + 3] << 8) | body[index + 4]);
        uint width = (uint)((body[index + 5] << 8) | body[index + 6]);
        return HeaderRead.Found(width, height);
      }

      index += segmentLength;
    }

    return HeaderRead.Truncated();
  }

  private static bool IsSof(byte marker) =>
    marker is >= 0xC0 and <= 0xC3
      or >= 0xC5 and <= 0xC7
      or >= 0xC9 and <= 0xCB
      or >= 0xCD and <= 0xCF;

  private static HeaderRead ReadWebp(ReadOnlySpan<byte> body)
  {
    int index = 12;
    while (index + 8 <= body.Length)
    {
      ReadOnlySpan<byte> tag = body.Slice(index, 4);
      uint size = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(body.Slice(index + 4, 4));
      if (size > (uint)(body.Length - (index + 8)))
      {
        return HeaderRead.Truncated();
      }

      int payload = index + 8;
      ReadOnlySpan<byte> chunk = body.Slice(payload, (int)size);
      if (tag.SequenceEqual("VP8X"u8))
      {
        return ReadVp8X(chunk);
      }

      if (tag.SequenceEqual("VP8L"u8))
      {
        return ReadVp8L(chunk);
      }

      if (tag.SequenceEqual("VP8 "u8))
      {
        return ReadVp8(chunk);
      }

      int next = payload + (int)size;
      if ((size & 1) == 1)
      {
        next++;
      }

      if (next > body.Length)
      {
        return HeaderRead.Truncated();
      }

      index = next;
    }

    return HeaderRead.Truncated();
  }

  private static HeaderRead ReadVp8X(ReadOnlySpan<byte> chunk)
  {
    if (chunk.Length < 10)
    {
      return HeaderRead.Truncated();
    }

    uint width = (uint)chunk[4] | ((uint)chunk[5] << 8) | ((uint)chunk[6] << 16);
    uint height = (uint)chunk[7] | ((uint)chunk[8] << 8) | ((uint)chunk[9] << 16);
    return HeaderRead.Found(width + 1, height + 1);
  }

  private static HeaderRead ReadVp8L(ReadOnlySpan<byte> chunk)
  {
    if (chunk.Length < 5 || chunk[0] != 0x2F)
    {
      return HeaderRead.Truncated();
    }

    uint bits = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(chunk[1..5]);
    if (bits >> 29 != 0)
    {
      return HeaderRead.Truncated();
    }

    uint width = (bits & 0x3FFF) + 1;
    uint height = ((bits >> 14) & 0x3FFF) + 1;
    return HeaderRead.Found(width, height);
  }

  private static HeaderRead ReadVp8(ReadOnlySpan<byte> chunk)
  {
    if (chunk.Length < 10)
    {
      return HeaderRead.Truncated();
    }

    if ((chunk[0] & 1) != 0)
    {
      return HeaderRead.Truncated();
    }

    if (chunk[3] != 0x9D || chunk[4] != 0x01 || chunk[5] != 0x2A)
    {
      return HeaderRead.Truncated();
    }

    uint width = (uint)(System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(chunk[6..8]) & 0x3FFF);
    uint height = (uint)(System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(chunk[8..10]) & 0x3FFF);
    return HeaderRead.Found(width, height);
  }

  private static string PrefixText(ReadOnlySpan<byte> body)
  {
    ReadOnlySpan<byte> payload = body;
    if (payload.Length >= 3 && payload[0] == 0xEF && payload[1] == 0xBB && payload[2] == 0xBF)
    {
      payload = payload[3..];
    }

    int length = Math.Min(payload.Length, 256);
    return System.Text.Encoding.UTF8.GetString(payload[..length]);
  }

  private readonly record struct HeaderRead(bool Ok, uint Width, uint Height)
  {
    public static HeaderRead Found(uint width, uint height) => new(true, width, height);

    public static HeaderRead Truncated() => new(false, 0, 0);
  }
}
