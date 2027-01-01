#region Purpose
// Bind an import apply to the preview the server actually ran.
#endregion

#region Design
// A client can hash a file without a preview, so the apply requires a token this type issued.
// The HMAC covers the actor, the digest, the feature's mapping string, and the expiry. The
// mapping string is where a feature puts destination concurrency versions. Actor and mapping
// reject CR and LF so they cannot shift the signed fields. The key is at least 32 bytes and
// is not stored here.
#endregion

namespace TimeWarp.Architecture.Documents;

public static class ImportPreviewToken
{
  public static string Issue(
    ReadOnlySpan<byte> key,
    string actor,
    string digestHex,
    string mapping,
    DateTimeOffset expiresAt)
  {
    ValidateKey(key);
    ValidateFields(actor, digestHex, mapping);
    long expiresUnixMilliseconds = expiresAt.ToUnixTimeMilliseconds();
    byte[] mac = Mac(key, actor, digestHex, mapping, expiresUnixMilliseconds);
    return string.Create(
      CultureInfo.InvariantCulture,
      $"{expiresUnixMilliseconds:x}.{Convert.ToHexStringLower(mac)}");
  }

  public static bool TryAccept(
    ReadOnlySpan<byte> key,
    string? token,
    string actor,
    string digestHex,
    string mapping,
    DateTimeOffset now)
  {
    ValidateKey(key);
    ValidateFields(actor, digestHex, mapping);
    if (string.IsNullOrEmpty(token))
    {
      return false;
    }

    int dot = token.IndexOf('.', StringComparison.Ordinal);
    if (dot <= 0 || dot != token.LastIndexOf('.', StringComparison.Ordinal))
    {
      return false;
    }

    if (!long.TryParse(token.AsSpan(0, dot), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out long expiresUnixMilliseconds))
    {
      return false;
    }

    if (now.ToUnixTimeMilliseconds() >= expiresUnixMilliseconds)
    {
      return false;
    }

    byte[] expected = Mac(key, actor, digestHex, mapping, expiresUnixMilliseconds);
    string expectedHex = Convert.ToHexStringLower(expected);
    string presented = token[(dot + 1)..];
    if (presented.Length != expectedHex.Length)
    {
      return false;
    }

    return CryptographicOperations.FixedTimeEquals(
      Encoding.UTF8.GetBytes(presented),
      Encoding.UTF8.GetBytes(expectedHex));
  }

  private static void ValidateKey(ReadOnlySpan<byte> key)
  {
    if (key.Length < 32)
    {
      throw new ArgumentException("Preview token key must be at least 32 bytes.", nameof(key));
    }
  }

  private static void ValidateFields(string actor, string digestHex, string mapping)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(actor);
    ArgumentException.ThrowIfNullOrWhiteSpace(mapping);
    if (actor.IndexOfAny('\r', '\n') >= 0 || mapping.IndexOfAny('\r', '\n') >= 0)
    {
      throw new ArgumentException("Actor and mapping must not contain line breaks.");
    }

    if (digestHex.Length != 64)
    {
      throw new ArgumentException("Digest must be 64 hex characters.", nameof(digestHex));
    }

    foreach (char character in digestHex)
    {
      if (character is not (>= '0' and <= '9' or >= 'a' and <= 'f'))
      {
        throw new ArgumentException("Digest must be lowercase hex.", nameof(digestHex));
      }
    }
  }

  private static byte[] Mac(ReadOnlySpan<byte> key, string actor, string digestHex, string mapping, long expiresUnixMilliseconds)
  {
    string payload = string.Create(
      CultureInfo.InvariantCulture,
      $"{actor}\n{digestHex}\n{mapping}\n{expiresUnixMilliseconds:x}");
    return HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(payload));
  }
}
