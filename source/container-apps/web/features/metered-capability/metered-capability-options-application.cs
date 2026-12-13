#region Purpose
// Host configuration for the metered pay-for-capability demo (binds to PaymentOptions for the gate).
#endregion

#region Design
// Section name "MeteredCapabilityOptions" (matches type name — AddFluentValidatedOptions binds by
// type name). Lives in web-application so the handler and validator share it with web-server's
// registration. Enabled must be the product decision for the paid surface — when false,
// MeteredCapabilityGate's payment branch returns 503 (never 402); prepaid credit can still debit
// when balance is sufficient. PayTo is a public receive address only — never a merchant private key.
// Resource defaults to the InvokeMeteredCapability route so challenge aliases normalize here.
// PayTo: EVM receive address (public). Never a private key.
// RequiresFacilitatorAuth: When true, facilitator auth material must be present (mainnet CDP).
// MppSettings: the MPP rail beside x402 (task 575-007); no RpcUri and no Lightning block keep the
// route x402 only. MppSettings:Lightning adds the lightning method (task 575-009). The route needs
// the agent bearer in Authorization, so its MPP challenge names the Payment-Authorization field
// for the credential.
#endregion

namespace TimeWarp.Architecture.Features.MeteredCapability.Application;

public class MeteredCapabilityOptions
{
  public const string SectionName = "MeteredCapabilityOptions";

  public bool Enabled { get; set; }

  public string PayTo { get; set; } = "";

  public string Network { get; set; } = "eip155:84532";

  public string Price { get; set; } = "$0.10";

  public string Resource { get; set; } = "/api/demo/metered-capability";

  public string FacilitatorBase { get; set; } = FacilitatorUrls.X402Org;

  public string Description { get; set; } = "Metered expensive capability demo";

  public string? Asset { get; set; }

  public bool RequiresFacilitatorAuth { get; set; }

  public bool HasFacilitatorAuth { get; set; }

  public MppSettings MppSettings { get; set; } = new();

  public PaymentOptions ToPaymentOptions(string? mppRealm = null) =>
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
      MppOptions = mppRealm is null ? null : MppSettings.ToMppOptions(Network, Asset, mppRealm, MppHeaders.PaymentAuthorization),
    };
}
