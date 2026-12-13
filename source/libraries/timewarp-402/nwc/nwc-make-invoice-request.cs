#region Purpose
// Parameters of NWC make_invoice: amount in millisatoshis, optional description, and invoice expiry.
#endregion

namespace TimeWarp.X402;

public sealed record NwcMakeInvoiceRequest(long AmountMsats, string? Description, TimeSpan Expiry);
