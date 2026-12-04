#region Purpose
// Discriminated outcomes of metered capability evaluation (credit debit and/or x402 payment).
#endregion

#region Design
// Mirrors PaymentGateOutcome for the payment branch; Granted is the metered success path after a
// ledger debit (and optional settle credit). Hosts map:
//   Unavailable → 503 (never 402)
//   Challenge / Rejected → 402 + PAYMENT-REQUIRED
//   Granted → 200 + business body (+ PAYMENT-RESPONSE when settlement funded the debit)
// Free routes never invoke MeteredCapabilityGate.
// MeteredCapabilityUnavailable: Payment feature off or misconfigured — host responds 503, never
// 402.
#endregion

namespace TimeWarp.X402;

public abstract record MeteredCapabilityOutcome;

public sealed record MeteredCapabilityUnavailable(
  PaymentConfigStatus PaymentConfigStatus,
  string ErrorCode,
  string Message) : MeteredCapabilityOutcome
{
  public PaymentErrorPayload ToErrorPayload() => new()
  {
    Error = ErrorCode,
    Message = Message,
  };
}

public sealed record MeteredCapabilityChallenge(
  PaymentRequiredPayload PaymentRequiredPayload,
  string PaymentRequiredHeader) : MeteredCapabilityOutcome;

public sealed record MeteredCapabilityRejected(
  string? Reason,
  PaymentRequiredPayload PaymentRequiredPayload,
  string PaymentRequiredHeader) : MeteredCapabilityOutcome;

public sealed record MeteredCapabilityGranted(
  decimal BalanceAfterDebit,
  string FundingSource,
  string? PaymentResponseHeader) : MeteredCapabilityOutcome
{
  public const string FundingCredit = "credit";

  public const string FundingPayment = "payment";
}
