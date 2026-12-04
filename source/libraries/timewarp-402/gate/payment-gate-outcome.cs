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
  string PaymentRequiredHeader) : PaymentGateOutcome;

public sealed record PaymentRejected(
  string? Reason,
  PaymentRequiredPayload PaymentRequiredPayload,
  string PaymentRequiredHeader) : PaymentGateOutcome;

public sealed record PaymentSettled(
  FacilitatorSettleResult FacilitatorSettleResult,
  string PaymentResponseHeader) : PaymentGateOutcome;
