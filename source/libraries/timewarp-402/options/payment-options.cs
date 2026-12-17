#region Purpose
// Seller-side configuration for a single paid resource (tip, meter, or other capability).
#endregion

#region Design
// Host-agnostic: env mapping (TIP_*, PAY_*, etc.) stays at the host (+). This type is the
// library's normalized view after the host has resolved flags and secrets.
// Enabled must be an explicit product decision — hosts should set Enabled only when the flag is
// the string "true" (tip-jar hard lesson: "1" / "false" / missing must not look enabled).
// FacilitatorUrl points at x402.org (testnet) or CDP-shaped production; auth headers are supplied
// by the IFacilitatorClient implementation, not stored as private keys on this options object.
// RequiresFacilitatorAuth + HasFacilitatorAuth model mainnet CDP: when the network is production
// and the host requires authenticated facilitator, missing auth is misconfiguration → 503, not 402.
// Enabled: When false, the gate returns 503-class disabled (never 402).
// PayTo: EVM receive address (public). Never a private key.
// RequiresFacilitatorAuth: When true, a valid facilitator auth configuration is required (e.g.
// mainnet CDP). Missing auth → misconfigured → 503, never 402.
// MppOptions: the Machine Payment Protocol rail offered beside x402 on the same resource (task 575-007).
// Null means x402 only; it is never a misconfiguration, so it never changes 402 into 503.
// LightningExactOptions: the x402 exact accept on a bip122 network (task 309), offered beside the
// eip155 accept and settled through the wallet's lookup_invoice, not the facilitator. Null, or
// options LightningExactScheme cannot offer, leave it out of the 402; like MppOptions it never
// turns a 402 into a 503.
// BazaarDiscovery: the Bazaar discovery declaration written into the challenge's extensions
// (task 309); null leaves extensions out.
// ResourceOrigin: the public origin (scheme and authority) of the host answering the request.
// When set, the challenge's resource.url is that origin plus Resource, the absolute URL Bazaar
// catalogs need; Resource itself stays the path everything else keys on.
#endregion

namespace TimeWarp.X402;

public sealed record PaymentOptions
{
  public required bool Enabled { get; init; }

  public required string PayTo { get; init; }

  public required string Network { get; init; }

  public required string Price { get; init; }

  public required string Resource { get; init; }

  public required string FacilitatorBase { get; init; }

  public string? Asset { get; init; }

  public string Description { get; init; } = "Paid resource";

  public string Scheme { get; init; } = "exact";

  public int X402Version { get; init; } = 2;

  public bool RequiresFacilitatorAuth { get; init; }

  public bool HasFacilitatorAuth { get; init; }

  public string MimeType { get; init; } = "application/json";

  public MppOptions? MppOptions { get; init; }

  public LightningExactOptions? LightningExactOptions { get; init; }

  public BazaarDiscovery? BazaarDiscovery { get; init; }

  public string? ResourceOrigin { get; init; }

  public static PaymentOptions CreateTestnetDefaults(
    string payTo,
    string resource,
    string price = "$0.10",
    string network = "eip155:84532") =>
    new()
    {
      Enabled = true,
      PayTo = payTo,
      Network = network,
      Price = price,
      Resource = resource,
      FacilitatorBase = FacilitatorUrls.X402Org,
      RequiresFacilitatorAuth = false,
      HasFacilitatorAuth = false,
    };
}
