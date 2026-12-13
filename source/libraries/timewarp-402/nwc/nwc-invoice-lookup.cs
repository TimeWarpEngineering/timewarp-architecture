#region Purpose
// Result of NWC lookup_invoice: the invoice state, settlement time, and preimage when the wallet has them.
#endregion

#region Design
// For the x402 Lightning path (task 309) and diagnostics; the MPP lightning method verifies by
// preimage and does not call lookup_invoice. State is the wallet's string (pending, settled,
// expired, failed) and Settled is true when it is settled or settled_at is present.
#endregion

namespace TimeWarp.X402;

public sealed record NwcInvoiceLookup(
  string PaymentHash,
  string? Invoice,
  long? AmountMsats,
  string? State,
  DateTimeOffset? SettledAt,
  string? Preimage,
  DateTimeOffset? ExpiresAt)
{
  public bool Settled =>
    SettledAt is not null || string.Equals(State, "settled", StringComparison.OrdinalIgnoreCase);
}
