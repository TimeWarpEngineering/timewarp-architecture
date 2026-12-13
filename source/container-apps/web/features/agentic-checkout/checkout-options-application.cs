#region Purpose
// Host configuration for agentic checkout: the x402 rail that pays for a session, and the session limits.
#endregion

#region Design
// Section "CheckoutOptions" (AddFluentValidatedOptions binds by type name). Enabled is the product
// decision to take payment: when false, or when the rail is unconfigured, completing a session
// answers 503 (never 402) while the catalog, sessions, and discovery documents still work. PayTo
// is a public receive address, never a private key. The price and challenge resource are not
// options: each session's total and complete route are (ToPaymentOptions), so the x402 challenge
// always matches the cart. SessionLifetimeMinutes bounds an unfinished session; MaxOpenSessions
// bounds the in-memory store so anonymous creates cannot grow it without limit.
// MppSettings: the MPP rail beside x402 on complete (task 575-007); no RpcUri keeps checkout x402
// only. A credit-pack cart needs the agent bearer in Authorization, so the MPP challenge names
// the Payment-Authorization field for the credential. Lightning (task 575-009) is not offered on
// checkout: its total is per session and the lightning method has a fixed sats price, so
// ToPaymentOptions passes includeLightning false and the validator refuses a Lightning block.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

public class CheckoutOptions
{
  public const string SectionName = "CheckoutOptions";

  public bool Enabled { get; set; }

  public string PayTo { get; set; } = "";

  public string Network { get; set; } = "eip155:84532";

  public string FacilitatorBase { get; set; } = FacilitatorUrls.X402Org;

  public string? Asset { get; set; }

  public bool RequiresFacilitatorAuth { get; set; }

  public bool HasFacilitatorAuth { get; set; }

  public int SessionLifetimeMinutes { get; set; } = 30;

  public int MaxOpenSessions { get; set; } = 1000;

  public MppSettings MppSettings { get; set; } = new();

  public PaymentOptions ToPaymentOptions(string price, string resource, string description, string? mppRealm = null) =>
    new()
    {
      Enabled = Enabled,
      PayTo = PayTo,
      Network = Network,
      Price = price,
      Resource = resource,
      FacilitatorBase = FacilitatorBase,
      Description = description,
      Asset = Asset,
      RequiresFacilitatorAuth = RequiresFacilitatorAuth,
      HasFacilitatorAuth = HasFacilitatorAuth,
      MimeType = "application/json",
      MppOptions = mppRealm is null ? null : MppSettings.ToMppOptions(Network, Asset, mppRealm, MppHeaders.PaymentAuthorization, includeLightning: false),
    };
}
