#region Purpose
// Host-agnostic metered capability: debit prepaid credit, else x402 pay-then-debit for one use.
#endregion

#region Design
// Distinct from voluntary tip: this gate always bills a principal for a capability —
// payment-as-product, not a tip jar. Policy (locked product decision 8 + /011/013):
// 1. Parse options.Price → major units; fail → Unavailable misconfigured (503 never 402)
// 2. If balance >= price → DebitAsync → Granted(funding=credit) — works even when payment is
//    disabled (prepaid credit is already owned; free routes still never call this gate). Debit
//    does not demote TrustTier (Funded is "has settled", not "has balance" — see
//    SettlementFundingService).
// 3. Else PaymentGate.EvaluateAsync:
// a. Unavailable → Unavailable HTTP 503
// b. Challenge / Rejected → pass through HTTP 402
//    c. Settled → SettlementFundingService.ApplyAsync (credit + Funded promote) then DebitAsync
//       → Granted(funding=payment, PAYMENT-RESPONSE header)
// Every debit carries an operation id (credit:{guid} for this request's prepaid debit,
// metered:{receiptId} after a settle), so a durable ledger that replays a statement debits once.
// Credit-before-debit on settle keeps "ledger debit on every success" and reuses idempotent
// receipt application so facilitator retries do not double-fund. Partial balances are not
// combined with a partial payment in v1 — insufficient total balance goes fully through payment.
// FREE ROUTES NEVER call this type (host routing isolation).
//
// Lifetime: depends on SettlementFundingService → IPrincipalStore (scoped under EF). Register
// MeteredCapabilityGate as scoped on hosts that use EF principal stores.
#endregion

namespace TimeWarp.X402;

public sealed class MeteredCapabilityGate
{
  private readonly PaymentGate PaymentGate;
  private readonly ICreditLedger CreditLedger;
  private readonly SettlementFundingService SettlementFundingService;

  public MeteredCapabilityGate(
    PaymentGate paymentGate,
    ICreditLedger creditLedger,
    SettlementFundingService settlementFundingService)
  {
    PaymentGate = paymentGate ?? throw new ArgumentNullException(nameof(paymentGate));
    CreditLedger = creditLedger ?? throw new ArgumentNullException(nameof(creditLedger));
    SettlementFundingService = settlementFundingService ?? throw new ArgumentNullException(nameof(settlementFundingService));
  }

  public Task<MeteredCapabilityOutcome> EvaluateAsync(
    PrincipalId principalId,
    PaymentOptions paymentOptions,
    string? paymentSignatureHeader,
    CancellationToken cancellationToken = default) =>
    EvaluateAsync(principalId, paymentOptions, new PaymentCredentials(paymentSignatureHeader, null), cancellationToken);

  public async Task<MeteredCapabilityOutcome> EvaluateAsync(
    PrincipalId principalId,
    PaymentOptions paymentOptions,
    PaymentCredentials paymentCredentials,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    ArgumentNullException.ThrowIfNull(paymentCredentials);

    if (principalId.IsEmpty)
    {
      throw new ArgumentException("PrincipalId must not be empty.", nameof(principalId));
    }

    if (!PaymentPrice.TryParseMajorUnits(paymentOptions.Price, out decimal price))
    {
      return new MeteredCapabilityUnavailable(
        PaymentConfigStatus.Misconfigured,
        PaymentConfigEvaluator.ErrorMisconfigured,
        "Payment price is missing or not a positive dollar amount.");
    }

    decimal balance = await CreditLedger
      .GetBalanceAsync(principalId, cancellationToken)
      .ConfigureAwait(false);

    if (balance >= price)
    {
      decimal after = await CreditLedger
        .DebitAsync(principalId, price, operationId: $"credit:{Guid.NewGuid():N}", cancellationToken)
        .ConfigureAwait(false);
      return new MeteredCapabilityGranted(
        after,
        MeteredCapabilityGranted.FundingCredit,
        PaymentResponseHeader: null);
    }

    PaymentGateOutcome paymentGateOutcome = await PaymentGate
      .EvaluateAsync(paymentOptions, paymentCredentials, cancellationToken)
      .ConfigureAwait(false);

    return paymentGateOutcome switch
    {
      PaymentUnavailable paymentUnavailable => new MeteredCapabilityUnavailable(
        paymentUnavailable.PaymentConfigStatus,
        paymentUnavailable.ErrorCode,
        paymentUnavailable.Message),
      PaymentChallenge paymentChallenge => new MeteredCapabilityChallenge(
        paymentChallenge.PaymentRequiredPayload,
        paymentChallenge.PaymentRequiredHeader)
      {
        PaymentAuthenticateHeaders = paymentChallenge.PaymentAuthenticateHeaders,
      },
      PaymentRejected paymentRejected => new MeteredCapabilityRejected(
        paymentRejected.Reason,
        paymentRejected.PaymentRequiredPayload,
        paymentRejected.PaymentRequiredHeader)
      {
        PaymentAuthenticateHeaders = paymentRejected.PaymentAuthenticateHeaders,
        ProblemType = paymentRejected.ProblemType,
      },
      PaymentSettled paymentSettled => await ApplySettlementThenDebitAsync(
        principalId,
        price,
        paymentSettled,
        cancellationToken).ConfigureAwait(false),
      _ => throw new InvalidOperationException(
        $"Unexpected payment gate outcome: {paymentGateOutcome.GetType().Name}"),
    };
  }

  private async Task<MeteredCapabilityGranted> ApplySettlementThenDebitAsync(
    PrincipalId principalId,
    decimal price,
    PaymentSettled paymentSettled,
    CancellationToken cancellationToken)
  {
    string receiptId = string.IsNullOrWhiteSpace(paymentSettled.FacilitatorSettleResult.Transaction)
      ? $"settle:{Guid.NewGuid():N}"
      : paymentSettled.FacilitatorSettleResult.Transaction;

    await SettlementFundingService
      .ApplyAsync(principalId, price, receiptId, cancellationToken)
      .ConfigureAwait(false);

    decimal after = await CreditLedger
      .DebitAsync(principalId, price, operationId: $"metered:{receiptId}", cancellationToken)
      .ConfigureAwait(false);

    return new MeteredCapabilityGranted(
      after,
      MeteredCapabilityGranted.FundingPayment,
      paymentSettled.PaymentResponseHeader)
    {
      PaymentReceiptHeader = paymentSettled.PaymentReceiptHeader,
    };
  }
}
