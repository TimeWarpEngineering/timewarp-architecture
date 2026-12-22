#region Purpose
// A parsed Nostr Wallet Connect string (nostr+walletconnect://<walletPubkey>?relay=…&secret=…) whose secret never prints.
#endregion

#region Design
// NIP-47 connection URI. The wallet pubkey is 32-byte x-only hex (lowercased), each relay is an
// absolute ws or wss URI (percent-decoded; at least one), and secret is a 32-byte secp256k1
// scalar in hex. Other parameters (lud16) are ignored. TryParse returns false on any malformed
// part and Parse throws a FormatException whose message never contains the input, so a bad
// string fails configuration without echoing the secret. This is a class, not a record, so no
// synthesized ToString or equality touches the secret; ToString prints the wallet pubkey and
// relays with the secret redacted. The secret is held as bytes and exposed only as a span to the
// NWC client in this assembly. The client pubkey (derived once) is what the wallet sees as the
// request author.
#endregion

namespace TimeWarp.X402;

public sealed class NwcConnection
{
  public const string Scheme = "nostr+walletconnect";

  private readonly byte[] SecretKey;

  private NwcConnection(string walletPubkey, IReadOnlyList<Uri> relays, byte[] secretKey)
  {
    WalletPubkey = walletPubkey;
    Relays = relays;
    SecretKey = secretKey;
    ClientPubkey = NostrKeys.GetPublicKeyHex(secretKey);
  }

  public string WalletPubkey { get; }

  public IReadOnlyList<Uri> Relays { get; }

  public string ClientPubkey { get; }

  internal ReadOnlySpan<byte> Secret => SecretKey;

  public static NwcConnection Parse(string? connectionString) =>
    TryParse(connectionString, out NwcConnection? nwcConnection)
      ? nwcConnection
      : throw new FormatException("The NWC connection string is malformed (expected nostr+walletconnect://<64-hex wallet pubkey>?relay=<wss URL>&secret=<64-hex secret>).");

  public static bool TryParse(string? connectionString, [NotNullWhen(true)] out NwcConnection? nwcConnection)
  {
    nwcConnection = null;
    if (string.IsNullOrWhiteSpace(connectionString))
    {
      return false;
    }

    string trimmed = connectionString.Trim();
    const string prefix = Scheme + ":";
    if (!trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
    {
      return false;
    }

    string rest = trimmed[prefix.Length..].TrimStart('/');
    int queryIndex = rest.IndexOf('?', StringComparison.Ordinal);
    if (queryIndex <= 0)
    {
      return false;
    }

    string walletPubkey = rest[..queryIndex].TrimEnd('/').ToLowerInvariant();
    if (!TryReadKey(walletPubkey, out byte[]? walletPubkeyBytes) || !NostrKeys.IsPublicKey(walletPubkeyBytes))
    {
      return false;
    }

    List<Uri> relays = [];
    byte[]? secretKey = null;
    foreach (string pair in rest[(queryIndex + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
    {
      int equalsIndex = pair.IndexOf('=', StringComparison.Ordinal);
      if (equalsIndex <= 0)
      {
        continue;
      }

      string name = pair[..equalsIndex];
      string value = Uri.UnescapeDataString(pair[(equalsIndex + 1)..].Replace('+', ' '));
      if (string.Equals(name, "relay", StringComparison.Ordinal))
      {
        if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? relayUri) || (relayUri.Scheme != "wss" && relayUri.Scheme != "ws"))
        {
          return false;
        }

        relays.Add(relayUri);
      }
      else if (string.Equals(name, "secret", StringComparison.Ordinal))
      {
        if (secretKey is not null || !TryReadKey(value.ToLowerInvariant(), out secretKey) || !NostrKeys.IsSecretKey(secretKey))
        {
          return false;
        }
      }
    }

    if (relays.Count == 0 || secretKey is null)
    {
      return false;
    }

    nwcConnection = new NwcConnection(walletPubkey, relays, secretKey);
    return true;
  }

  public override string ToString() =>
    Scheme + "://" + WalletPubkey + "?"
    + string.Concat(Relays.Select(static relayUri => "relay=" + Uri.EscapeDataString(relayUri.OriginalString) + "&"))
    + "secret=<redacted>";

  private static bool TryReadKey(string hex, [NotNullWhen(true)] out byte[]? key)
  {
    key = null;
    if (hex.Length != NostrKeys.KeyLength * 2)
    {
      return false;
    }

    foreach (char character in hex)
    {
      if (character is not ((>= '0' and <= '9') or (>= 'a' and <= 'f')))
      {
        return false;
      }
    }

    key = Convert.FromHexString(hex);
    return true;
  }
}
