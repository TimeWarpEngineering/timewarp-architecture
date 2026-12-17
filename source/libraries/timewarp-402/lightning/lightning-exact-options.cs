#region Purpose
// Settings for the x402 exact accept on a bip122 (Bitcoin Lightning) network: the receive-only NWC wallet, the price in sats, and the CAIP-2 network.
#endregion

#region Design
// Task 309, the x402 twin of LightningChargeOptions (MPP). Network is CAIP-2 bip122:<first 32 hex
// of the genesis hash>, as the software tip jar and Alby's x402 facilitator use; ToInvoiceNetwork
// maps it to the BOLT11 network name Bolt11Invoice reads (mainnet, signet, regtest), and an
// unknown network maps to null so the accept is left out. AmountSats is the price; the accept's
// amount is AmountSats * 1000 millisatoshis (x402 atomic units for asset BTC). PayTo is the public
// Lightning Address shown in the accept (LUD-16, for example tip@timewarp.software); when null the
// accept's payTo is the invoice itself, which carries the destination. InvoiceExpiry is the
// invoice lifetime the wallet is asked for and the accept's maxTimeoutSeconds: a buyer pays and
// retries inside it, and a retry after the invoice expired is refused, which also bounds how long
// a paid invoice can be replayed after the in-memory consume-once store restarts. WalletTimeout
// bounds each make_invoice and lookup_invoice call. NwcConnection.ToString redacts the secret, so
// this record's synthesized ToString is safe to log.
#endregion

namespace TimeWarp.X402;

public sealed record LightningExactOptions
{
  public const string Bip122Mainnet = "bip122:000000000019d6689c085ae165831e93";

  public const string Bip122Signet = "bip122:00000008819873e925422c1ff0f99f7c";

  public const string Bip122Regtest = "bip122:0f9188f13cb7b2c71f2a335e3a4fc328";

  public required NwcConnection NwcConnection { get; init; }

  public required long AmountSats { get; init; }

  public string Network { get; init; } = Bip122Mainnet;

  public string? PayTo { get; init; }

  public TimeSpan InvoiceExpiry { get; init; } = TimeSpan.FromHours(1);

  public TimeSpan WalletTimeout { get; init; } = TimeSpan.FromSeconds(8);

  public long AmountMsats => AmountSats * 1000;

  public bool IsOfferable =>
    AmountSats >= 1
    && AmountSats <= long.MaxValue / 1000
    && InvoiceExpiry > TimeSpan.Zero
    && ToInvoiceNetwork(Network) is not null;

  public static string? ToInvoiceNetwork(string? network) => network switch
  {
    Bip122Mainnet => LightningChargeOptions.Mainnet,
    Bip122Signet => "signet",
    Bip122Regtest => "regtest",
    _ => null,
  };

  public static string? FromInvoiceNetwork(string? invoiceNetwork) => invoiceNetwork switch
  {
    LightningChargeOptions.Mainnet => Bip122Mainnet,
    "signet" => Bip122Signet,
    "regtest" => Bip122Regtest,
    _ => null,
  };
}
