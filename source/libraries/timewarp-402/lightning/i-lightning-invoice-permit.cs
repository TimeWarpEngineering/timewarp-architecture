#region Purpose
// Port a host uses to cap how many Lightning invoices unpaid 402s may create.
#endregion

#region Design
// Task 309. Every unpaid 402 that offers the bip122 accept asks the operator's wallet for a fresh
// invoice, and paid routes such as the tip are anonymous. TryAcquire returns a lease held until
// make_invoice returns, or null when the host's cap is full; a null lease leaves the Lightning
// accept out of that 402, the same degrade path as a wallet outage. The web app implements it
// with LightningInvoiceLimiter, so the x402 accept and the MPP lightning method share one window.
#endregion

namespace TimeWarp.X402;

public interface ILightningInvoicePermit
{
  IDisposable? TryAcquire();
}
