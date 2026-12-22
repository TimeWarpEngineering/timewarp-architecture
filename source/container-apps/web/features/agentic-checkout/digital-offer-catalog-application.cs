#region Purpose
// The fixed catalog of digital offers agentic checkout sells: a voluntary tip and a prepaid metered-API credit pack.
#endregion

#region Design
// Digital goods only: no shipping, no stock. Prices are integer minor units of Currency.
// The credit pack's CreditAmount is in the credit ledger's unit (major units of the currency,
// the same unit MeteredCapabilityOptions.Price debits), so one pack ($1.00) pays for ten $0.10
// metered calls. Completing a cart with a credit pack credits the paying agent's ledger through
// SettlementFundingService, the path a settled metered call already uses. The tip grants nothing
// but the thank-you; it is the same voluntary gratuity as /api/tip, bought through a cart.
// Offer ids are stable wire values: UCP item ids and ACP item ids are these strings.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

public sealed record DigitalOffer(string OfferId, string Title, string Description, long UnitAmountMinor, decimal CreditAmount);

public static class DigitalOfferCatalog
{
  public const string Currency = "USD";
  public const string TipOfferId = "tip";
  public const string CreditPackOfferId = "metered-api-credit-pack";

  public static IReadOnlyList<DigitalOffer> All { get; } =
  [
    new
    (
      TipOfferId,
      "Voluntary tip",
      "A voluntary tip to the site operator. Site content stays free; this is not a content fee.",
      UnitAmountMinor: 10,
      CreditAmount: 0m
    ),
    new
    (
      CreditPackOfferId,
      "Prepaid metered-API credit pack",
      "Adds $1.00 of prepaid credit to the paying agent's ledger for GET /api/demo/metered-capability. "
        + "Completing a cart with this offer needs the agent's bearer token (Authorization: Bearer) and a DPoP proof header signed by the agent key; see /auth.md.",
      UnitAmountMinor: 100,
      CreditAmount: 1.00m
    ),
  ];

  public static DigitalOffer? Find(string offerId) =>
    All.FirstOrDefault(digitalOffer => string.Equals(digitalOffer.OfferId, offerId, StringComparison.Ordinal));

  public static IReadOnlyList<CheckoutOfferView> ToViews() =>
    [.. All.Select(static digitalOffer => new CheckoutOfferView(digitalOffer.OfferId, digitalOffer.Title, digitalOffer.Description, digitalOffer.UnitAmountMinor))];
}
