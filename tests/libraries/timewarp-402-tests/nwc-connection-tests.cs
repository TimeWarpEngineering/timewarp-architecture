#region Purpose
// NwcConnection parses nostr+walletconnect strings, refuses malformed ones as misconfigured, and never prints the secret.
#endregion

#region Design
// The secret is FakeNwcRelay.ClientSecretHex; every assertion that prints a connection or an
// error checks that this hex is absent.
#endregion

namespace NwcConnection_;

internal class Parse
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Parse>();

  public static Task Valid_string_reads_wallet_relays_and_client_key()
  {
    string connectionString = FakeNwcRelay.ConnectionString("wss://relay.getalby.com/v1", "wss://relay.example.test") + "&lud16=tips%40example.test";

    var nwcConnection = NwcConnection.Parse(connectionString);

    nwcConnection.WalletPubkey.ShouldBe(FakeNwcRelay.WalletPubkey);
    nwcConnection.Relays.Select(static relayUri => relayUri.OriginalString).ShouldBe(["wss://relay.getalby.com/v1", "wss://relay.example.test"]);
    nwcConnection.ClientPubkey.ShouldBe(NostrKeys.GetPublicKeyHex(Convert.FromHexString(FakeNwcRelay.ClientSecretHex)));

    return Task.CompletedTask;
  }

  public static Task ToString_redacts_the_secret()
  {
    var nwcConnection = NwcConnection.Parse(FakeNwcRelay.ConnectionString("wss://relay.getalby.com/v1"));
    LightningChargeOptions lightningChargeOptions = new() { NwcConnection = nwcConnection, AmountSats = 21 };

    nwcConnection.ToString().ShouldContain("secret=<redacted>");
    nwcConnection.ToString().ShouldNotContain(FakeNwcRelay.ClientSecretHex);
    lightningChargeOptions.ToString().ShouldNotContain(FakeNwcRelay.ClientSecretHex);

    return Task.CompletedTask;
  }

  public static Task Malformed_strings_are_refused_without_echoing_the_secret()
  {
    string valid = FakeNwcRelay.ConnectionString("wss://relay.getalby.com/v1");
    string[] malformed =
    [
      "",
      valid.Replace("nostr+walletconnect", "nostr+wallet", StringComparison.Ordinal),
      valid.Replace(FakeNwcRelay.WalletPubkey, "abcd", StringComparison.Ordinal),
      valid.Replace(FakeNwcRelay.WalletPubkey, new string('f', 64), StringComparison.Ordinal),
      valid.Replace("relay=wss", "relay=https", StringComparison.Ordinal),
      valid.Replace("relay=", "relays=", StringComparison.Ordinal),
      valid.Replace("secret=" + FakeNwcRelay.ClientSecretHex, "secret=zz" + FakeNwcRelay.ClientSecretHex[2..], StringComparison.Ordinal),
      valid.Replace("secret=" + FakeNwcRelay.ClientSecretHex, "secret=" + new string('0', 64), StringComparison.Ordinal),
      valid.Replace("&secret=" + FakeNwcRelay.ClientSecretHex, "", StringComparison.Ordinal),
    ];

    foreach (string connectionString in malformed)
    {
      NwcConnection.TryParse(connectionString, out _).ShouldBeFalse(connectionString);
      FormatException formatException = Should.Throw<FormatException>(() => NwcConnection.Parse(connectionString));
      formatException.Message.ShouldNotContain(FakeNwcRelay.ClientSecretHex[4..]);
    }

    return Task.CompletedTask;
  }
}
