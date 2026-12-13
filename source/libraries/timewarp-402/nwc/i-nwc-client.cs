#region Purpose
// Receive-only Nostr Wallet Connect (NIP-47) port: create an invoice and look one up. No pay_invoice.
#endregion

#region Design
// The connection rides each call, so one client serves every surface's wallet. Both calls throw
// NwcException when the wallet answers with an error or no relay answers in time.
#endregion

namespace TimeWarp.X402;

public interface INwcClient
{
  Task<NwcInvoice> MakeInvoiceAsync(NwcConnection nwcConnection, NwcMakeInvoiceRequest nwcMakeInvoiceRequest, CancellationToken cancellationToken = default);

  Task<NwcInvoiceLookup> LookupInvoiceAsync(NwcConnection nwcConnection, string paymentHash, CancellationToken cancellationToken = default);
}
