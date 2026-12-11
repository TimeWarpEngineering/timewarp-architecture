#region Purpose
// Read-only wire shapes every agentic checkout operation returns: the session, its line items, the offer list, and the status enum.
#endregion

#region Design
// Every checkout operation answers with the same session snapshot, so the snapshot is one
// get-only display type shared by the operations' Response classes (read-only sharing, not an
// I*Details edit shape). Amounts are integer minor units of Currency (cents for USD), the unit
// UCP and ACP both use, so an adapter never rounds. CheckoutSessionStatus members are PascalCase
// on the wire (ContractSerializationDefaults); the UCP and ACP adapters map them to their own
// snake_case status strings. CompleteInProgress is the short window while the payment gate runs;
// update and cancel answer 409 during it.
// CreditsGranted is the metered-API credit the completed session added to the paying agent's
// ledger (0 when the cart held no credit pack). PaymentTransaction is the x402 settlement
// transaction, present once the session completed.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

public enum CheckoutSessionStatus
{
  ReadyForPayment = 0,
  CompleteInProgress = 1,
  Completed = 2,
  Canceled = 3,
}

public sealed class CheckoutOfferView
{
  [Description("Catalog offer id a checkout item names.")]
  public string OfferId { get; }

  [Description("Offer title.")]
  public string Title { get; }

  [Description("What the buyer receives.")]
  public string Description { get; }

  [Description("Unit price in minor units of the currency (cents for USD).")]
  public long UnitAmountMinor { get; }

  public CheckoutOfferView(string offerId, string title, string description, long unitAmountMinor)
  {
    OfferId = Guard.Against.NullOrEmpty(offerId);
    Title = Guard.Against.NullOrEmpty(title);
    Description = Guard.Against.NullOrEmpty(description);
    UnitAmountMinor = Guard.Against.NegativeOrZero(unitAmountMinor);
  }
}

public sealed class CheckoutLineItemView
{
  [Description("Catalog offer id.")]
  public string OfferId { get; }

  [Description("Offer title.")]
  public string Title { get; }

  [Description("Units of the offer.")]
  public int Quantity { get; }

  [Description("Unit price in minor units of the currency.")]
  public long UnitAmountMinor { get; }

  [Description("Line total in minor units (unit price times quantity).")]
  public long AmountMinor { get; }

  public CheckoutLineItemView(string offerId, string title, int quantity, long unitAmountMinor, long amountMinor)
  {
    OfferId = Guard.Against.NullOrEmpty(offerId);
    Title = Guard.Against.NullOrEmpty(title);
    Quantity = Guard.Against.NegativeOrZero(quantity);
    UnitAmountMinor = Guard.Against.NegativeOrZero(unitAmountMinor);
    AmountMinor = Guard.Against.NegativeOrZero(amountMinor);
  }
}

public sealed class CheckoutSessionView
{
  [Description("The checkout session id.")]
  public CheckoutSessionId CheckoutSessionId { get; }

  [Description("Where the session is in its lifecycle.")]
  public CheckoutSessionStatus CheckoutSessionStatus { get; }

  [Description("ISO 4217 currency code of every amount.")]
  public string Currency { get; }

  [Description("The offers in the cart.")]
  public IReadOnlyList<CheckoutLineItemView> LineItems { get; }

  [Description("Amount due in minor units of the currency.")]
  public long TotalMinor { get; }

  [Description("When an unfinished session is discarded.")]
  public DateTimeOffset ExpiresAt { get; }

  [Description("x402 settlement transaction, present once the session completed.")]
  public string? PaymentTransaction { get; }

  [Description("Metered-API credit added to the paying agent's ledger on completion (0 when none).")]
  public decimal CreditsGranted { get; }

  public CheckoutSessionView
  (
    CheckoutSessionId checkoutSessionId,
    CheckoutSessionStatus checkoutSessionStatus,
    string currency,
    IReadOnlyList<CheckoutLineItemView> lineItems,
    long totalMinor,
    DateTimeOffset expiresAt,
    string? paymentTransaction,
    decimal creditsGranted
  )
  {
    if (checkoutSessionId.IsEmpty)
    {
      throw new ArgumentException("CheckoutSessionId cannot be empty.", nameof(checkoutSessionId));
    }

    CheckoutSessionId = checkoutSessionId;
    CheckoutSessionStatus = checkoutSessionStatus;
    Currency = Guard.Against.NullOrEmpty(currency);
    LineItems = Guard.Against.Null(lineItems);
    TotalMinor = Guard.Against.Negative(totalMinor);
    ExpiresAt = expiresAt;
    PaymentTransaction = paymentTransaction;
    CreditsGranted = Guard.Against.Negative(creditsGranted);
  }
}
