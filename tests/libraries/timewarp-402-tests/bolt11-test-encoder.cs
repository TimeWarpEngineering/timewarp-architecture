#region Purpose
// Builds BOLT11 strings for tests (bech32 checksum, timestamp, p and x fields, a zero signature) so a fake wallet can issue real-looking invoices.
#endregion

#region Design
// Test-only: production never encodes invoices. The amount is written in the smallest exact unit
// (n when the msat amount divides by 100, else p), the payment hash is the p field (52 words),
// and expiry is the x field. The signature is 104 zero words because Bolt11Invoice does not
// check it. Decoding the spec's own vectors is covered by Bolt11Invoice_ tests, so this encoder
// only has to round-trip through the production reader.
#endregion

namespace TimeWarp.X402.TestSupport;

internal static class Bolt11TestEncoder
{
  private const string Charset = "qpzry9x8gf2tvdw0s3jn54khce6mua7l";

  public static string Encode(string currencyPrefix, long amountMsats, byte[] paymentHash, DateTimeOffset timestamp, TimeSpan expiry)
  {
    string amount = amountMsats % 100 == 0
      ? (amountMsats / 100).ToString(CultureInfo.InvariantCulture) + "n"
      : (amountMsats * 10).ToString(CultureInfo.InvariantCulture) + "p";
    string humanReadablePart = "ln" + currencyPrefix + amount;
    List<byte> words = [.. ToWords(timestamp.ToUnixTimeSeconds(), 7)];
    AddField(words, 1, ToWordsFromBytes(paymentHash));
    long expirySeconds = (long)expiry.TotalSeconds;
    int expiryWordCount = 1;
    while (expirySeconds >> (5 * expiryWordCount) > 0)
    {
      expiryWordCount++;
    }

    AddField(words, 6, ToWords(expirySeconds, expiryWordCount));
    words.AddRange(new byte[104]);
    byte[] checksum = Checksum(humanReadablePart, words);
    StringBuilder stringBuilder = new(humanReadablePart);
    stringBuilder.Append('1');
    foreach (byte word in words.Concat(checksum))
    {
      stringBuilder.Append(Charset[word]);
    }

    return stringBuilder.ToString();
  }

  private static void AddField(List<byte> words, byte type, byte[] data)
  {
    words.Add(type);
    words.Add((byte)(data.Length / 32));
    words.Add((byte)(data.Length % 32));
    words.AddRange(data);
  }

  private static byte[] ToWords(long value, int count)
  {
    byte[] words = new byte[count];
    for (int index = count - 1; index >= 0; index--)
    {
      words[index] = (byte)(value & 31);
      value >>= 5;
    }

    return words;
  }

  private static byte[] ToWordsFromBytes(byte[] bytes)
  {
    List<byte> words = [];
    int accumulator = 0;
    int bits = 0;
    foreach (byte value in bytes)
    {
      accumulator = ((accumulator << 8) | value) & 0xfff;
      bits += 8;
      while (bits >= 5)
      {
        bits -= 5;
        words.Add((byte)((accumulator >> bits) & 31));
      }
    }

    if (bits > 0)
    {
      words.Add((byte)((accumulator << (5 - bits)) & 31));
    }

    return [.. words];
  }

  private static byte[] Checksum(string humanReadablePart, List<byte> words)
  {
    List<byte> values = [];
    values.AddRange(humanReadablePart.Select(static character => (byte)(character >> 5)));
    values.Add(0);
    values.AddRange(humanReadablePart.Select(static character => (byte)(character & 31)));
    values.AddRange(words);
    values.AddRange(new byte[6]);
    uint polyMod = PolyMod(values) ^ 1;
    byte[] checksum = new byte[6];
    for (int index = 0; index < 6; index++)
    {
      checksum[index] = (byte)((polyMod >> (5 * (5 - index))) & 31);
    }

    return checksum;
  }

  private static uint PolyMod(List<byte> values)
  {
    uint[] generators = [0x3b6a57b2, 0x26508e6d, 0x1ea119fa, 0x3d4233dd, 0x2a1462b3];
    uint checksum = 1;
    foreach (byte value in values)
    {
      uint top = checksum >> 25;
      checksum = ((checksum & 0x1ffffff) << 5) ^ value;
      for (int index = 0; index < 5; index++)
      {
        if (((top >> index) & 1) == 1)
        {
          checksum ^= generators[index];
        }
      }
    }

    return checksum;
  }
}
