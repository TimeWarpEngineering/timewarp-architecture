#region Purpose
// The agentic checkout primitive: open, read, update, pay for, and cancel a session over the offer catalog.
#endregion

#region Design
// Every checkout operation handler calls this service, and the UCP and ACP adapters reach it
// through those handlers, so one implementation owns the lifecycle. Results are the session view
// or a SharedProblemDetails whose Status is the HTTP status and whose "error" extension is a
// stable machine code the adapters copy into their protocol messages:
//   400 unknown_offer · 401 agent_bearer_required · 402 payment_required (x402 challenge) ·
//   404 checkout_session_not_found · 409 checkout_session_not_open · 503 checkout_busy /
//   checkout_payment_disabled / the payment gate's error code.
// Complete: TryBeginComplete freezes the cart in the same lock that moves the session to
// CompleteInProgress, so an Update cannot swap the cart after the buyer check. When that frozen
// cart holds credit, resolve the agent buyer; no buyer → 401 before PaymentGate (no charge without
// an owner for the credit) and AbortComplete. Then PaymentGate with the frozen total as the x402
// price and the session's complete route as the challenge resource. Settled → credit the agent's
// ledger (SettlementFundingService, receipt = settlement transaction or session id) and
// FinishComplete with the credits actually applied; any other outcome → AbortComplete so the
// agent can retry. A payment token in the body wins over
// the PAYMENT-SIGNATURE header (UCP and ACP carry the credential in the body).
// Payment headers go through IPaymentHttpContext, as the tip jar's do: PAYMENT-REQUIRED on 402,
// PAYMENT-RESPONSE on a settled 200.
// MPP beside x402 (task 575-007): with CheckoutOptions:MppSettings on, the 402 also carries
// WWW-Authenticate: Payment for the session total (its challenge names Payment-Authorization,
// because a credit-pack cart needs the agent bearer in Authorization). A verified MPP credential
// settles like x402 (the tx hash is the transaction and the credit receipt) and the 200 carries
// Payment-Receipt.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout.Application;

public sealed class CheckoutService
{
  public const string ErrorUnknownOffer = "unknown_offer";
  public const string ErrorAgentBearerRequired = "agent_bearer_required";
  public const string ErrorPaymentRequired = "payment_required";
  public const string ErrorNotFound = "checkout_session_not_found";
  public const string ErrorNotOpen = "checkout_session_not_open";
  public const string ErrorBusy = "checkout_busy";
  public const string ErrorPaymentDisabled = "checkout_payment_disabled";

  private readonly ICheckoutSessionStore CheckoutSessionStore;
  private readonly IOptions<CheckoutOptions> Options;
  private readonly PaymentGate PaymentGate;
  private readonly IPaymentHttpContext PaymentHttpContext;
  private readonly ICheckoutBuyerContext CheckoutBuyerContext;
  private readonly SettlementFundingService SettlementFundingService;
  private readonly TimeProvider TimeProvider;

  public CheckoutService
  (
    ICheckoutSessionStore checkoutSessionStore,
    IOptions<CheckoutOptions> options,
    PaymentGate paymentGate,
    IPaymentHttpContext paymentHttpContext,
    ICheckoutBuyerContext checkoutBuyerContext,
    SettlementFundingService settlementFundingService,
    TimeProvider timeProvider
  )
  {
    CheckoutSessionStore = checkoutSessionStore;
    Options = options;
    PaymentGate = paymentGate;
    PaymentHttpContext = paymentHttpContext;
    CheckoutBuyerContext = checkoutBuyerContext;
    SettlementFundingService = settlementFundingService;
    TimeProvider = timeProvider;
  }

  public bool PaymentEnabled => Options.Value.Enabled;

  public OneOf<CheckoutSessionView, SharedProblemDetails> Create(IReadOnlyList<CheckoutItem> items)
  {
    OneOf<IReadOnlyList<CheckoutLine>, SharedProblemDetails> lines = ToLines(items);
    if (lines.IsT1)
    {
      return lines.AsT1;
    }

    CheckoutOptions checkoutOptions = Options.Value;
    DateTimeOffset now = TimeProvider.GetUtcNow();
    CheckoutSession checkoutSession = new
    (
      CheckoutSessionId.New(),
      lines.AsT0,
      now.AddMinutes(checkoutOptions.SessionLifetimeMinutes)
    );

    if (!CheckoutSessionStore.TryAdd(checkoutSession, checkoutOptions.MaxOpenSessions, now))
    {
      return Problem(503, "Checkout busy", "Too many open checkout sessions. Try again later.", ErrorBusy);
    }

    return checkoutSession.ToView();
  }

  public OneOf<CheckoutSessionView, SharedProblemDetails> Get(CheckoutSessionId checkoutSessionId)
  {
    CheckoutSession? checkoutSession = Find(checkoutSessionId);
    return checkoutSession is null ? NotFound(checkoutSessionId) : checkoutSession.ToView();
  }

  public OneOf<CheckoutSessionView, SharedProblemDetails> Update(CheckoutSessionId checkoutSessionId, IReadOnlyList<CheckoutItem> items)
  {
    CheckoutSession? checkoutSession = Find(checkoutSessionId);
    if (checkoutSession is null)
    {
      return NotFound(checkoutSessionId);
    }

    OneOf<IReadOnlyList<CheckoutLine>, SharedProblemDetails> lines = ToLines(items);
    if (lines.IsT1)
    {
      return lines.AsT1;
    }

    return checkoutSession.ReplaceLines(lines.AsT0) == CheckoutTransition.Applied
      ? checkoutSession.ToView()
      : NotOpen(checkoutSession);
  }

  public OneOf<CheckoutSessionView, SharedProblemDetails> Cancel(CheckoutSessionId checkoutSessionId)
  {
    CheckoutSession? checkoutSession = Find(checkoutSessionId);
    if (checkoutSession is null)
    {
      return NotFound(checkoutSessionId);
    }

    return checkoutSession.Cancel() == CheckoutTransition.Applied
      ? checkoutSession.ToView()
      : NotOpen(checkoutSession);
  }

  public async Task<OneOf<CheckoutSessionView, SharedProblemDetails>> CompleteAsync
  (
    CheckoutSessionId checkoutSessionId,
    string? paymentToken,
    CancellationToken cancellationToken
  )
  {
    CheckoutSession? checkoutSession = Find(checkoutSessionId);
    if (checkoutSession is null)
    {
      return NotFound(checkoutSessionId);
    }

    if (checkoutSession.TryBeginComplete(out IReadOnlyList<CheckoutLine> frozenLines) != CheckoutTransition.Applied)
    {
      return NotOpen(checkoutSession);
    }

    try
    {
      PrincipalId? buyerPrincipalId = null;
      if (frozenLines.Any(static checkoutLine => checkoutLine.CreditAmount > 0m))
      {
        buyerPrincipalId = await CheckoutBuyerContext.GetAgentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
        if (buyerPrincipalId is null)
        {
          return Problem
          (
            401,
            "Agent bearer required",
            "This cart holds a metered-API credit pack. Send the agent's bearer token (Authorization: Bearer) with a DPoP proof header signed by the agent key, so the credit has an owner. See /auth.md.",
            ErrorAgentBearerRequired
          );
        }
      }

      return await PayAsync(checkoutSession, frozenLines, paymentToken, buyerPrincipalId, cancellationToken).ConfigureAwait(false);
    }
    finally
    {
      checkoutSession.AbortComplete();
    }
  }

  public static string CompleteResource(CheckoutSessionId checkoutSessionId) =>
    "/" + new TimeWarp.Architecture.Features.AgenticCheckout.CompleteCheckoutSession.Command { CheckoutSessionId = checkoutSessionId }.GetRoute();

  private async Task<OneOf<CheckoutSessionView, SharedProblemDetails>> PayAsync
  (
    CheckoutSession checkoutSession,
    IReadOnlyList<CheckoutLine> lines,
    string? paymentToken,
    PrincipalId? buyerPrincipalId,
    CancellationToken cancellationToken
  )
  {
    long totalMinor = lines.Sum(static checkoutLine => checkoutLine.AmountMinor);
    string price = "$" + (totalMinor / 100m).ToString("0.00", CultureInfo.InvariantCulture);
    string description = "Agentic checkout " + checkoutSession.CheckoutSessionId + ": "
      + string.Join(", ", lines.Select(static checkoutLine => checkoutLine.Quantity.ToString(CultureInfo.InvariantCulture) + " x " + checkoutLine.DigitalOffer.Title));
    var paymentOptions = Options.Value.ToPaymentOptions(price, CompleteResource(checkoutSession.CheckoutSessionId), description, PaymentHttpContext.PaymentRealm);
    string? signature = string.IsNullOrWhiteSpace(paymentToken) ? PaymentHttpContext.PaymentSignatureHeader : paymentToken;
    PaymentCredentials paymentCredentials = new(signature, PaymentHttpContext.PaymentCredentials.PaymentAuthorization);

    PaymentGateOutcome paymentGateOutcome = await PaymentGate
      .EvaluateAsync(paymentOptions, paymentCredentials, cancellationToken)
      .ConfigureAwait(false);

    switch (paymentGateOutcome)
    {
      case PaymentSettled paymentSettled:
        return await SettleAsync(checkoutSession, lines, paymentSettled, buyerPrincipalId, cancellationToken).ConfigureAwait(false);
      case PaymentChallenge paymentChallenge:
        PaymentHttpContext.SetPaymentRequiredHeader(paymentChallenge.PaymentRequiredHeader);
        PaymentHttpContext.AddPaymentAuthenticateHeaders(paymentChallenge.PaymentAuthenticateHeaders);
        return PaymentRequired(reason: null, paymentChallenge.PaymentAuthenticateHeaders.Count > 0 ? MppProblemTypes.PaymentRequired : null);
      case PaymentRejected paymentRejected:
        PaymentHttpContext.SetPaymentRequiredHeader(paymentRejected.PaymentRequiredHeader);
        PaymentHttpContext.AddPaymentAuthenticateHeaders(paymentRejected.PaymentAuthenticateHeaders);
        return PaymentRequired(
          paymentRejected.Reason,
          paymentRejected.PaymentAuthenticateHeaders.Count > 0 ? paymentRejected.ProblemType ?? MppProblemTypes.PaymentRequired : null);
      case PaymentUnavailable paymentUnavailable:
        return Unavailable(paymentUnavailable);
      default:
        return Problem(500, "Unexpected payment outcome", "Unhandled outcome type: " + paymentGateOutcome.GetType().Name, "payment_unexpected");
    }
  }

  private async Task<OneOf<CheckoutSessionView, SharedProblemDetails>> SettleAsync
  (
    CheckoutSession checkoutSession,
    IReadOnlyList<CheckoutLine> lines,
    PaymentSettled paymentSettled,
    PrincipalId? buyerPrincipalId,
    CancellationToken cancellationToken
  )
  {
    string? transaction = paymentSettled.FacilitatorSettleResult.Transaction;
    decimal credits = lines.Sum(static checkoutLine => checkoutLine.CreditAmount);
    decimal creditsApplied = 0m;
    if (credits > 0m && buyerPrincipalId is PrincipalId principalId)
    {
      string receiptId = "checkout:" + (string.IsNullOrWhiteSpace(transaction) ? checkoutSession.CheckoutSessionId.ToString() : transaction);
      await SettlementFundingService.ApplyAsync(principalId, credits, receiptId, cancellationToken).ConfigureAwait(false);
      creditsApplied = credits;
    }

    if (!string.IsNullOrWhiteSpace(paymentSettled.PaymentResponseHeader))
    {
      PaymentHttpContext.SetPaymentResponseHeader(paymentSettled.PaymentResponseHeader);
    }

    if (!string.IsNullOrWhiteSpace(paymentSettled.PaymentReceiptHeader))
    {
      PaymentHttpContext.SetPaymentReceiptHeader(paymentSettled.PaymentReceiptHeader);
    }

    checkoutSession.FinishComplete(transaction, creditsApplied);
    return checkoutSession.ToView();
  }

  private CheckoutSession? Find(CheckoutSessionId checkoutSessionId) =>
    CheckoutSessionStore.Find(checkoutSessionId, TimeProvider.GetUtcNow());

  private static OneOf<IReadOnlyList<CheckoutLine>, SharedProblemDetails> ToLines(IReadOnlyList<CheckoutItem> items)
  {
    List<CheckoutLine> lines = [];
    foreach (CheckoutItem checkoutItem in items)
    {
      DigitalOffer? digitalOffer = DigitalOfferCatalog.Find(checkoutItem.OfferId);
      if (digitalOffer is null)
      {
        return Problem(400, "Unknown offer", "No offer has the id '" + checkoutItem.OfferId + "'. GET /api/checkout/offers lists them.", ErrorUnknownOffer);
      }

      lines.Add(new CheckoutLine(digitalOffer, checkoutItem.Quantity));
    }

    return lines;
  }

  private static SharedProblemDetails NotFound(CheckoutSessionId checkoutSessionId) =>
    Problem(404, "Checkout session not found", "No open checkout session has the id " + checkoutSessionId + ". It may have expired.", ErrorNotFound);

  private static SharedProblemDetails NotOpen(CheckoutSession checkoutSession)
  {
    CheckoutSessionStatus checkoutSessionStatus = checkoutSession.CurrentCheckoutSessionStatus;
    SharedProblemDetails sharedProblemDetails = Problem
    (
      409,
      "Checkout session not open",
      "The checkout session is " + checkoutSessionStatus + "; only a session that is ready for payment can change.",
      ErrorNotOpen
    );
    sharedProblemDetails.Extensions["status"] = checkoutSessionStatus.ToString();
    return sharedProblemDetails;
  }

  private static SharedProblemDetails PaymentRequired(string? reason, string? problemType)
  {
    SharedProblemDetails sharedProblemDetails = Problem
    (
      402,
      "Payment required",
      string.IsNullOrWhiteSpace(reason)
        ? "Pay the session total with x402: present the signed payload from the PAYMENT-REQUIRED challenge."
        : "Payment rejected: " + reason + ". Present a valid x402 payment for the session total.",
      ErrorPaymentRequired
    );
    sharedProblemDetails.Type = problemType;
    sharedProblemDetails.Extensions["payment"] = true;
    if (!string.IsNullOrWhiteSpace(reason))
    {
      sharedProblemDetails.Extensions["reason"] = reason;
    }

    return sharedProblemDetails;
  }

  private static SharedProblemDetails Unavailable(PaymentUnavailable paymentUnavailable)
  {
    PaymentErrorPayload paymentErrorPayload = paymentUnavailable.ToErrorPayload();
    bool disabled = paymentUnavailable.PaymentConfigStatus == PaymentConfigStatus.Disabled;
    SharedProblemDetails sharedProblemDetails = Problem
    (
      503,
      "Checkout payment unavailable",
      disabled ? "Checkout payment is not enabled on this deployment." : paymentErrorPayload.Message,
      disabled ? ErrorPaymentDisabled : paymentErrorPayload.Error
    );
    sharedProblemDetails.Extensions["payment"] = paymentErrorPayload.Payment;
    sharedProblemDetails.Extensions["ok"] = paymentErrorPayload.Ok;
    return sharedProblemDetails;
  }

  private static SharedProblemDetails Problem(int status, string title, string detail, string error)
  {
    SharedProblemDetails sharedProblemDetails = new()
    {
      Title = title,
      Status = status,
      Detail = detail,
    };
    sharedProblemDetails.Extensions["error"] = error;
    sharedProblemDetails.Extensions["checkout"] = true;
    return sharedProblemDetails;
  }
}
