#region Purpose
// The cart line a create or update request sends, and the rules every cart shares.
#endregion

#region Design
// CreateCheckoutSession and UpdateCheckoutSession both carry Items (update replaces the cart),
// so the list shape and its rules live here once (ICheckoutItems + CheckoutItemsValidator) and
// each operation's validator composes them. NotEmpty on Items makes the list required in the
// OpenAPI document. An unknown OfferId is the handler's 400 (unknown_offer): the catalog is
// application data, not a contract rule. MaxItems and MaxQuantity keep one session small.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

public sealed class CheckoutItem
{
  [Description("Catalog offer id from GET /api/checkout/offers.")]
  public string OfferId { get; set; } = null!;

  [Description("Units of the offer, 1 to 100.")]
  public int Quantity { get; set; }
}

public interface ICheckoutItems
{
  [Description("The cart: one entry per offer, 1 to 10 entries.")]
  List<CheckoutItem> Items { get; set; }
}

public sealed class CheckoutItemsValidator : AbstractValidator<ICheckoutItems>
{
  public const int MaxItems = 10;
  public const int MaxQuantity = 100;
  public const int MaxOfferIdLength = 64;

  public CheckoutItemsValidator()
  {
    RuleFor(checkoutItems => checkoutItems.Items)
      .NotEmpty()
      .Must(items => items is null || items.Count <= MaxItems)
      .WithMessage($"A checkout holds at most {MaxItems} items.");
    RuleForEach(checkoutItems => checkoutItems.Items).ChildRules(inlineValidator =>
    {
      inlineValidator.RuleFor(checkoutItem => checkoutItem.OfferId).NotEmpty().MaximumLength(MaxOfferIdLength);
      inlineValidator.RuleFor(checkoutItem => checkoutItem.Quantity).InclusiveBetween(1, MaxQuantity);
    });
  }
}
