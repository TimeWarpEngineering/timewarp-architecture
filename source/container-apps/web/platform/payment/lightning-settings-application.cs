#region Purpose
// Operator settings for the MPP lightning method on one paid surface: the receive-only Alby Hub NWC connection and the price in sats.
#endregion

#region Design
// Task 575-009. An empty NwcConnection is the off switch (Lightning off, not misconfigured, never
// a 503). NwcConnection is a secret: it comes from user secrets or the deployment's secret store
// (TipOptions__MppSettings__LightningSettings__NwcConnection and the like), is never committed, and is
// never logged; this class has no ToString override that prints it and the validator's messages
// never echo it. Create the Alby Hub connection with only make_invoice and lookup_invoice
// permissions and a zero budget, so the secret cannot spend. PriceSats is the price in sats (the
// surface's dollar Price is not converted). Network names the invoices' chain (mainnet, regtest,
// signet) and must match the wallet. The parsed connection is cached per string value (one
// reference swap, so a concurrent reader sees a matching pair), since payment options are rebuilt
// on every request.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class LightningSettings
{
  private Tuple<string, NwcConnection?>? ParsedConnection;

  public string? NwcConnection { get; set; }

  public long PriceSats { get; set; }

  public string Network { get; set; } = LightningChargeOptions.Mainnet;

  public int InvoiceTimeoutSeconds { get; set; } = 8;

  public bool Enabled => !string.IsNullOrWhiteSpace(NwcConnection);

  public LightningChargeOptions? ToLightningChargeOptions()
  {
    if (!Enabled || PriceSats < 1)
    {
      return null;
    }

    NwcConnection? nwcConnection = Parse();
    return nwcConnection is null
      ? null
      : new LightningChargeOptions
      {
        NwcConnection = nwcConnection,
        AmountSats = PriceSats,
        Network = Network,
        InvoiceTimeout = TimeSpan.FromSeconds(InvoiceTimeoutSeconds),
      };
  }

  private NwcConnection? Parse()
  {
    string connectionString = NwcConnection!.Trim();
    Tuple<string, NwcConnection?>? parsedConnection = ParsedConnection;
    if (parsedConnection is null || !string.Equals(parsedConnection.Item1, connectionString, StringComparison.Ordinal))
    {
      NwcConnection? nwcConnection = TimeWarp.X402.NwcConnection.TryParse(connectionString, out NwcConnection? parsedNwcConnection) ? parsedNwcConnection : null;
      parsedConnection = Tuple.Create(connectionString, nwcConnection);
      ParsedConnection = parsedConnection;
    }

    return parsedConnection.Item2;
  }
}
