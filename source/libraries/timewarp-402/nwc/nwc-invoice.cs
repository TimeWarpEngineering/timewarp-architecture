#region Purpose
// Result of NWC make_invoice: the BOLT11 invoice, its payment hash, amount, and expiry.
#endregion

#region Design
// AmountMsats is what the wallet reports (falls back to the requested amount). ExpiresAt is the
// wallet's expires_at when it sent one. PaymentHash is the wallet's payment_hash (lowercase hex,
// empty when the wallet omitted it); the lightning method still decodes the invoice and uses the
// hash in the invoice itself.
#endregion

namespace TimeWarp.X402;

public sealed record NwcInvoice(string Invoice, string PaymentHash, long AmountMsats, DateTimeOffset? ExpiresAt);
