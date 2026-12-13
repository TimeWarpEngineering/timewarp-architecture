#region Purpose
// Reads the fields of a BOLT11 invoice the lightning charge method checks: network, amount, payment hash, timestamp, and expiry.
#endregion

#region Design
// BOLT #11: bech32 (not bech32m, no 90-character limit) of hrp "ln" + currency prefix + optional
// amount, then a 35-bit timestamp, tagged fields, and a 520-bit signature. The checksum is
// verified and mixed case is refused. Currency prefixes map to the lightning-charge draft's
// network names (bc mainnet, bcrt regtest, tbs signet); tb (testnet) reads as "testnet", which
// the draft does not list. The amount multiplier m/u/n/p becomes millisatoshis (a p amount that
// is not a whole msat is refused). The payment hash is the first p field with data_length 52, as
// the spec says to skip others; expiry is the x field, 3600 seconds when absent. The signature is
// not checked: the server only reads invoices its own wallet just created, and this reader exists
// so the challenge's amount and paymentHash are taken from the invoice itself (draft 7.2).
#endregion

namespace TimeWarp.X402;

public sealed record Bolt11Invoice(
  string Network,
  long? AmountMsats,
  string PaymentHash,
  DateTimeOffset Timestamp,
  TimeSpan Expiry)
{
  private const string Charset = "qpzry9x8gf2tvdw0s3jn54khce6mua7l";

  private const int ChecksumLength = 6;

  private const int TimestampWords = 7;

  private const int SignatureWords = 104;

  private const int PaymentHashType = 1;

  private const int ExpiryType = 6;

  private const int PaymentHashWords = 52;

  private static readonly TimeSpan DefaultExpiry = TimeSpan.FromSeconds(3600);

  public DateTimeOffset ExpiresAt => Timestamp + Expiry;

  public static Bolt11Invoice? TryParse(string? invoice)
  {
    if (string.IsNullOrWhiteSpace(invoice))
    {
      return null;
    }

    string trimmed = invoice.Trim();
    string lowered = trimmed.ToLowerInvariant();
    if (!string.Equals(trimmed, lowered, StringComparison.Ordinal) && !string.Equals(trimmed, trimmed.ToUpperInvariant(), StringComparison.Ordinal))
    {
      return null;
    }

    int separatorIndex = lowered.AsSpan().LastIndexOf('1');
    if (separatorIndex < 3 || lowered.Length - separatorIndex - 1 < TimestampWords + SignatureWords + ChecksumLength)
    {
      return null;
    }

    string humanReadablePart = lowered[..separatorIndex];
    byte[] words = new byte[lowered.Length - separatorIndex - 1];
    for (int index = 0; index < words.Length; index++)
    {
      int value = Charset.IndexOf(lowered[separatorIndex + 1 + index], StringComparison.Ordinal);
      if (value < 0)
      {
        return null;
      }

      words[index] = (byte)value;
    }

    if (!VerifyChecksum(humanReadablePart, words)
      || !TryReadHumanReadablePart(humanReadablePart, out string? network, out long? amountMsats))
    {
      return null;
    }

    byte[] data = words[..^ChecksumLength];
    long timestamp = ReadNumber(data.AsSpan(0, TimestampWords));
    int fieldsEnd = data.Length - SignatureWords;
    string? paymentHash = null;
    TimeSpan expiry = DefaultExpiry;
    int position = TimestampWords;
    while (position + 3 <= fieldsEnd)
    {
      int type = data[position];
      int length = (data[position + 1] * 32) + data[position + 2];
      position += 3;
      if (position + length > fieldsEnd)
      {
        return null;
      }

      ReadOnlySpan<byte> field = data.AsSpan(position, length);
      if (type == PaymentHashType && length == PaymentHashWords && paymentHash is null)
      {
        paymentHash = Convert.ToHexStringLower(ToBytes(field)[..32]);
      }
      else if (type == ExpiryType && length is > 0 and <= 12)
      {
        expiry = TimeSpan.FromSeconds(ReadNumber(field));
      }

      position += length;
    }

    if (position != fieldsEnd || paymentHash is null)
    {
      return null;
    }

    return new Bolt11Invoice(network, amountMsats, paymentHash, DateTimeOffset.FromUnixTimeSeconds(timestamp), expiry);
  }

  private static bool TryReadHumanReadablePart(string humanReadablePart, [NotNullWhen(true)] out string? network, out long? amountMsats)
  {
    network = null;
    amountMsats = null;
    if (!humanReadablePart.StartsWith("ln", StringComparison.Ordinal))
    {
      return false;
    }

    string rest = humanReadablePart[2..];
    (string Prefix, string Network)[] prefixes = [("bcrt", "regtest"), ("bc", "mainnet"), ("tbs", "signet"), ("tb", "testnet")];
    foreach ((string prefix, string prefixNetwork) in prefixes)
    {
      if (rest.StartsWith(prefix, StringComparison.Ordinal))
      {
        network = prefixNetwork;
        rest = rest[prefix.Length..];
        break;
      }
    }

    if (network is null)
    {
      return false;
    }

    if (rest.Length == 0)
    {
      return true;
    }

    char multiplier = rest[^1];
    string digits = char.IsAsciiDigit(multiplier) ? rest : rest[..^1];
    if (digits.Length == 0 || digits[0] == '0' || !digits.All(char.IsAsciiDigit)
      || !BigInteger.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out BigInteger amountBigInteger))
    {
      return false;
    }

    BigInteger milliSatoshisBigInteger;
    switch (char.IsAsciiDigit(multiplier) ? ' ' : multiplier)
    {
      case ' ':
        milliSatoshisBigInteger = amountBigInteger * 100_000_000_000;
        break;
      case 'm':
        milliSatoshisBigInteger = amountBigInteger * 100_000_000;
        break;
      case 'u':
        milliSatoshisBigInteger = amountBigInteger * 100_000;
        break;
      case 'n':
        milliSatoshisBigInteger = amountBigInteger * 100;
        break;
      case 'p':
        if (amountBigInteger % 10 != 0)
        {
          return false;
        }

        milliSatoshisBigInteger = amountBigInteger / 10;
        break;
      default:
        return false;
    }

    if (milliSatoshisBigInteger > long.MaxValue)
    {
      return false;
    }

    amountMsats = (long)milliSatoshisBigInteger;
    return true;
  }

  private static bool VerifyChecksum(string humanReadablePart, byte[] words)
  {
    uint checksum = 1;
    foreach (char character in humanReadablePart)
    {
      checksum = PolyMod(checksum, (byte)(character >> 5));
    }

    checksum = PolyMod(checksum, 0);
    foreach (char character in humanReadablePart)
    {
      checksum = PolyMod(checksum, (byte)(character & 31));
    }

    foreach (byte word in words)
    {
      checksum = PolyMod(checksum, word);
    }

    return checksum == 1;
  }

  private static uint PolyMod(uint checksum, byte value)
  {
    uint top = checksum >> 25;
    checksum = ((checksum & 0x1ffffff) << 5) ^ value;
    uint[] generators = [0x3b6a57b2, 0x26508e6d, 0x1ea119fa, 0x3d4233dd, 0x2a1462b3];
    for (int index = 0; index < generators.Length; index++)
    {
      if (((top >> index) & 1) == 1)
      {
        checksum ^= generators[index];
      }
    }

    return checksum;
  }

  private static long ReadNumber(ReadOnlySpan<byte> words)
  {
    long value = 0;
    foreach (byte word in words)
    {
      value = (value << 5) | word;
    }

    return value;
  }

  private static byte[] ToBytes(ReadOnlySpan<byte> words)
  {
    byte[] bytes = new byte[words.Length * 5 / 8];
    int accumulator = 0;
    int bits = 0;
    int index = 0;
    foreach (byte word in words)
    {
      accumulator = ((accumulator << 5) | word) & 0x1fff;
      bits += 5;
      if (bits >= 8 && index < bytes.Length)
      {
        bits -= 8;
        bytes[index++] = (byte)((accumulator >> bits) & 0xff);
      }
    }

    return bytes;
  }
}
