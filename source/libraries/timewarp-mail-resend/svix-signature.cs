#region Purpose
// Verify the original Svix payload bytes in both optional Resend packages.
#endregion

namespace TimeWarp.Mail;

internal static class SvixSignature
{
  internal static bool Verify(string? secret, ReadOnlySpan<byte> body, string id, string timestamp, string signatures)
  {
    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(signatures) ||
        !long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out long seconds) ||
        seconds < now - 300 || seconds > now + 300)
    {
      return false;
    }

    if (secret?.StartsWith("whsec_", StringComparison.Ordinal) != true)
    {
      return false;
    }

    byte[] key = new byte[secret.Length];
    if (!Convert.TryFromBase64Chars(secret.AsSpan(6), key, out int length) || length == 0)
    {
      return false;
    }

    using var incrementalHash = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, key.AsSpan(0, length));
    incrementalHash.AppendData(Encoding.UTF8.GetBytes($"{id}.{timestamp}."));
    incrementalHash.AppendData(body);
    byte[] expected = incrementalHash.GetHashAndReset();
    Span<byte> supplied = stackalloc byte[32];
    foreach (string signature in signatures.Split(' ', StringSplitOptions.RemoveEmptyEntries))
    {
      if (signature.StartsWith("v1,", StringComparison.Ordinal) &&
          Convert.TryFromBase64Chars(signature.AsSpan(3), supplied, out int written) &&
          CryptographicOperations.FixedTimeEquals(expected, supplied[..written]))
      {
        return true;
      }
    }

    return false;
  }
}
