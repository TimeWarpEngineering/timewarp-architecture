#region Purpose
// Settings for the MPP lightning charge method on one resource: the receive-only NWC wallet, the price in sats, and the network.
#endregion

#region Design
// draft-lightning-charge-00. AmountSats is the price (Lightning has its own unit, so the
// resource's dollar Price is not converted). Network is the draft's methodDetails.network
// (mainnet, regtest, or signet) and must match the invoices the wallet issues. NwcConnection is
// the parsed connection whose secret only signs NWC requests: the Alby Hub connection is created
// with make_invoice and lookup_invoice only, so it cannot spend. NwcConnection.ToString redacts
// the secret, so this record's synthesized ToString is safe to log. InvoiceTimeout bounds the
// make_invoice call on the 402 path; when it runs out the 402 goes out without a lightning
// challenge.
#endregion

namespace TimeWarp.X402;

public sealed record LightningChargeOptions : MppMethodOptions
{
  public const string MethodName = "lightning";

  public const string SatCurrency = "sat";

  public const string Mainnet = "mainnet";

  public static readonly IReadOnlyList<string> Networks = [Mainnet, "regtest", "signet"];

  public override string Method => MethodName;

  public required NwcConnection NwcConnection { get; init; }

  public required long AmountSats { get; init; }

  public string Network { get; init; } = Mainnet;

  public TimeSpan InvoiceTimeout { get; init; } = TimeSpan.FromSeconds(8);
}
