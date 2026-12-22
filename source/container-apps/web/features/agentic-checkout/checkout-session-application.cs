#region Purpose
// One agentic checkout session held in memory: its cart, status, expiry, and payment result.
#endregion

#region Design
// Mutable, guarded by GateLock. Every read and write of the mutable members happens under it, and
// ToView copies them under it, so a reader never sees half a transition. The payment gate's
// network call is not made under the lock: TryBeginComplete moves ReadyForPayment to
// CompleteInProgress and hands back the cart it froze in that same lock, the payment runs on that
// snapshot, then FinishComplete or AbortComplete ends the window. ReplaceLines is refused while
// CompleteInProgress, so the frozen cart is the cart that is priced, settled, and shown.
// Lines are replaced whole by ReplaceLines (UCP PUT and ACP update both replace the cart).
// The transition methods return a CheckoutTransition so the service maps a refused transition
// to one conflict problem without reading status twice.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

public sealed record CheckoutLine(DigitalOffer DigitalOffer, int Quantity)
{
  public long AmountMinor => DigitalOffer.UnitAmountMinor * Quantity;

  public decimal CreditAmount => DigitalOffer.CreditAmount * Quantity;
}

public enum CheckoutTransition
{
  Applied = 0,
  NotReady = 1,
}

public sealed class CheckoutSession
{
  private readonly Lock GateLock = new();
  private IReadOnlyList<CheckoutLine> Lines;
  private CheckoutSessionStatus CheckoutSessionStatus;
  private string? PaymentTransaction;
  private decimal CreditsGranted;

  public CheckoutSessionId CheckoutSessionId { get; }

  public DateTimeOffset ExpiresAt { get; }

  public CheckoutSession(CheckoutSessionId checkoutSessionId, IReadOnlyList<CheckoutLine> lines, DateTimeOffset expiresAt)
  {
    CheckoutSessionId = checkoutSessionId;
    ArgumentNullException.ThrowIfNull(lines);
    if (lines.Count == 0)
    {
      throw new ArgumentException("A checkout session needs at least one line.", nameof(lines));
    }

    Lines = lines.ToList();
    ExpiresAt = expiresAt;
    CheckoutSessionStatus = CheckoutSessionStatus.ReadyForPayment;
  }

  public bool IsExpired(DateTimeOffset now)
  {
    lock (GateLock)
    {
      return now >= ExpiresAt && CheckoutSessionStatus is CheckoutSessionStatus.ReadyForPayment;
    }
  }

  public CheckoutSessionStatus CurrentCheckoutSessionStatus
  {
    get
    {
      lock (GateLock)
      {
        return CheckoutSessionStatus;
      }
    }
  }

  public CheckoutTransition ReplaceLines(IReadOnlyList<CheckoutLine> lines)
  {
    ArgumentNullException.ThrowIfNull(lines);
    lock (GateLock)
    {
      if (CheckoutSessionStatus is not CheckoutSessionStatus.ReadyForPayment)
      {
        return CheckoutTransition.NotReady;
      }

      Lines = lines.ToList();
      return CheckoutTransition.Applied;
    }
  }

  public CheckoutTransition TryBeginComplete(out IReadOnlyList<CheckoutLine> frozenLines)
  {
    lock (GateLock)
    {
      frozenLines = Lines;
      if (CheckoutSessionStatus is not CheckoutSessionStatus.ReadyForPayment)
      {
        return CheckoutTransition.NotReady;
      }

      CheckoutSessionStatus = CheckoutSessionStatus.CompleteInProgress;
      return CheckoutTransition.Applied;
    }
  }

  public void FinishComplete(string? paymentTransaction, decimal creditsGranted)
  {
    lock (GateLock)
    {
      CheckoutSessionStatus = CheckoutSessionStatus.Completed;
      PaymentTransaction = paymentTransaction;
      CreditsGranted = creditsGranted;
    }
  }

  public void AbortComplete()
  {
    lock (GateLock)
    {
      if (CheckoutSessionStatus is CheckoutSessionStatus.CompleteInProgress)
      {
        CheckoutSessionStatus = CheckoutSessionStatus.ReadyForPayment;
      }
    }
  }

  public CheckoutTransition Cancel()
  {
    lock (GateLock)
    {
      if (CheckoutSessionStatus is CheckoutSessionStatus.Canceled)
      {
        return CheckoutTransition.Applied;
      }

      if (CheckoutSessionStatus is not CheckoutSessionStatus.ReadyForPayment)
      {
        return CheckoutTransition.NotReady;
      }

      CheckoutSessionStatus = CheckoutSessionStatus.Canceled;
      return CheckoutTransition.Applied;
    }
  }

  public CheckoutSessionView ToView()
  {
    lock (GateLock)
    {
      List<CheckoutLineItemView> lineItems =
      [
        .. Lines.Select
        (
          static checkoutLine => new CheckoutLineItemView(checkoutLine.DigitalOffer.OfferId, checkoutLine.DigitalOffer.Title, checkoutLine.Quantity, checkoutLine.DigitalOffer.UnitAmountMinor, checkoutLine.AmountMinor)
        ),
      ];

      return new CheckoutSessionView
      (
        CheckoutSessionId,
        CheckoutSessionStatus,
        DigitalOfferCatalog.Currency,
        lineItems,
        Lines.Sum(static checkoutLine => checkoutLine.AmountMinor),
        ExpiresAt,
        PaymentTransaction,
        CreditsGranted
      );
    }
  }
}
