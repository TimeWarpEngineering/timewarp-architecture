#region Purpose
// Discriminated outcomes of the payment gate for host HTTP mapping (no ASP.NET dependency).
#endregion

#region Design
// Hosts map:
//   Unavailable → 503 + PaymentErrorPayload (never PAYMENT-REQUIRED)
// Challenge → 402 + PAYMENT-REQUIRED header
// Rejected → 402 + PAYMENT-REQUIRED (retry) + optional invalid reason
// Settled → 200 + PAYMENT-RESPONSE + host business body
// Free routes never invoke the gate — isolation is a host routing concern (tip-jar hard lesson).
// PaymentUnavailable: Payment feature off or misconfigured — host must respond 503, never 402.
// MPP (task 575-007): Challenge and Rejected also carry PaymentAuthenticateHeaders, one
// WWW-Authenticate: Payment value per offered method (empty when MPP is off), and the host sends
// them on the same 402 as PAYMENT-REQUIRED. Rejected.ProblemType is the paymentauth.org type of
// an MPP rejection (null for an x402 rejection). Settled through MPP has an empty
// PaymentResponseHeader (no x402 settlement) and a PaymentReceiptHeader for Payment-Receipt.
#endregion

namespace TimeWarp.X402;

public abstract record PaymentGateOutcome;

public sealed record PaymentUnavailable(
  PaymentConfigStatus PaymentConfigStatus,
  string ErrorCode,
  string Message) : PaymentGateOutcome
{
  public PaymentErrorPayload ToErrorPayload() => new()
  {
    Error = ErrorCode,
    Message = Message,
  };
}

public sealed record PaymentChallenge(
  PaymentRequiredPayload PaymentRequiredPayload,
  string PaymentRequiredHeader) : PaymentGateOutcome
{
  public IReadOnlyList<string> PaymentAuthenticateHeaders { get; init; } = [];
}

public sealed record PaymentRejected(
  string? Reason,
  PaymentRequiredPayload PaymentRequiredPayload,
  string PaymentRequiredHeader) : PaymentGateOutcome
{
  public IReadOnlyList<string> PaymentAuthenticateHeaders { get; init; } = [];

  public string? ProblemType { get; init; }
}

public sealed record PaymentSettled(
  FacilitatorSettleResult FacilitatorSettleResult,
  string PaymentResponseHeader) : PaymentGateOutcome
{
  public string? PaymentReceiptHeader { get; init; }
}
