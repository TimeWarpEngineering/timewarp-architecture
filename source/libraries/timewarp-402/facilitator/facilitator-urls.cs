#region Purpose
// Well-known facilitator base URLs (public constants only — no secrets).
#endregion
#region Design
// FacilitatorUrls: Documented facilitator endpoints. Secrets never live here.
#endregion

namespace TimeWarp.X402;

public static class FacilitatorUrls
{
  public const string X402Org = "https://x402.org/facilitator";

  public const string CdpPlatform = "https://api.cdp.coinbase.com/platform/v2/x402";
}
