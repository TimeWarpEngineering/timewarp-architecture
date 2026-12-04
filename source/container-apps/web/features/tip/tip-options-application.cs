#region Purpose
// Host configuration for the voluntary x402 tip jar (binds to PaymentOptions for PaymentGate).
#endregion

#region Design
// Section name "TipOptions" (matches type name — AddFluentValidatedOptions binds by type name).
// Distinct from MeteredCapability : voluntary gratuity, no ledger debit, no agent auth.
// Enabled must be an explicit product decision — when false, PaymentGate returns 503 (never 402).
// PayTo is a public receive address only — never a merchant private key (tip-jar hard lesson).
// Env overlay (TIP_ENABLED, TIP_PAY_TO, TIP_NETWORK, TIP_PRICE, TIP_FACILITATOR_URL, TIP_ASSET)
// is applied in TipOptionsEnvironment so operators can match timewarp-software var names.
// Resource defaults to /api/tip — the canonical tip action URL. Discovery alias bare /api →
// /api/tip is TipDiscoveryAlias on web-server + exact ingress pin; challenge Resource
// stays /api/tip.
// Enabled: When false, tip path returns 503 (tips disabled — never 402).
// PayTo: EVM receive address (public). Never a private key.
// RequiresFacilitatorAuth: When true, facilitator auth material must be present (mainnet CDP).
#endregion

namespace TimeWarp.Architecture.Features.Tip.Application;

using TimeWarp.X402;

public class TipOptions
{
  public const string SectionName = "TipOptions";

  public bool Enabled { get; set; }

  public string PayTo { get; set; } = "";

  public string Network { get; set; } = "eip155:84532";

  public string Price { get; set; } = "$0.10";

  public string Resource { get; set; } = "/api/tip";

  public string FacilitatorBase { get; set; } = FacilitatorUrls.X402Org;

  public string Description { get; set; } =
    "Voluntary tip to TimeWarp Engineering. Content remains free; this is not a content fee.";

  public string? Asset { get; set; }

  public bool RequiresFacilitatorAuth { get; set; }

  public bool HasFacilitatorAuth { get; set; }

  public PaymentOptions ToPaymentOptions() =>
    new()
    {
      Enabled = Enabled,
      PayTo = PayTo,
      Network = Network,
      Price = Price,
      Resource = Resource,
      FacilitatorBase = FacilitatorBase,
      Description = Description,
      Asset = Asset,
      RequiresFacilitatorAuth = RequiresFacilitatorAuth,
      HasFacilitatorAuth = HasFacilitatorAuth,
      MimeType = "application/json",
    };
}
