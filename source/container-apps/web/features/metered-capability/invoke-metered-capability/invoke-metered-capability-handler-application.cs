#region Purpose
// Server-side handler for the metered capability demo: bill credit or x402, then return a demo payload.
#endregion

#region Design
// Maps MeteredCapabilityGate outcomes to OneOf + payment headers via IPaymentHttpContext:
//   Granted → 200 Response (optional PAYMENT-RESPONSE)
//   Challenge / Rejected → 402 SharedProblemDetails + PAYMENT-REQUIRED
//   Unavailable → 503 SharedProblemDetails with payment error body fields in Extensions
// IAgentCallerContext null is defense-in-depth (endpoint is [EndpointAuthorize] demo:invoke).
// Free routes never reach this handler. Distinct from tip: always debits on success.
// On PaymentSettled, MeteredCapabilityGate uses SettlementFundingService (credit + TrustTier.Funded);
// debit never demotes tier.
// Handle: Defense-in-depth: endpoint policy should have rejected already (IdentityProblems is
// identity-slice-internal — do not cross-slice-reference it).
// MPP beside x402 (task 575-007): the 402 also carries WWW-Authenticate: Payment when
// MeteredCapabilityOptions:MppSettings is on (evm, lightning, or both; task 575-009). The bearer already holds Authorization, so the
// challenge names Payment-Authorization for the MPP credential; a verified one answers 200 with
// Payment-Receipt.
#endregion

namespace TimeWarp.Architecture.Features.MeteredCapability.Application;

using static TimeWarp.Architecture.Features.MeteredCapability.InvokeMeteredCapability;

public sealed partial class InvokeMeteredCapability
{
  public class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IAgentCallerContext AgentCallerContext;
    private readonly MeteredCapabilityGate MeteredCapabilityGate;
    private readonly IOptions<MeteredCapabilityOptions> Options;
    private readonly IPaymentHttpContext PaymentHttpContext;

    public Handler(
      IAgentCallerContext agentCallerContext,
      MeteredCapabilityGate meteredCapabilityGate,
      IOptions<MeteredCapabilityOptions> options,
      IPaymentHttpContext paymentHttpContext)
    {
      AgentCallerContext = agentCallerContext;
      MeteredCapabilityGate = meteredCapabilityGate;
      Options = options;
      PaymentHttpContext = paymentHttpContext;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query query,
      CancellationToken cancellationToken)
    {
      AgentCaller? agentCaller = AgentCallerContext.GetCurrentCaller();
      if (agentCaller is null)
      {
        return new SharedProblemDetails
        {
          Title = "Unauthorized",
          Status = 401,
          Detail = "A valid agent bearer token is required.",
        };
      }

      var paymentOptions = Options.Value.ToPaymentOptions(PaymentHttpContext.PaymentRealm);
      MeteredCapabilityOutcome meteredCapabilityOutcome = await MeteredCapabilityGate
        .EvaluateAsync(
          agentCaller.ActorPrincipalId,
          paymentOptions,
          PaymentHttpContext.PaymentCredentials,
          cancellationToken)
        .ConfigureAwait(false);

      return meteredCapabilityOutcome switch
      {
        MeteredCapabilityGranted meteredCapabilityGranted => MapGranted(meteredCapabilityGranted),
        MeteredCapabilityChallenge meteredCapabilityChallenge => MapChallenge(meteredCapabilityChallenge, invalidReason: null, problemType: null),
        MeteredCapabilityRejected meteredCapabilityRejected => MapChallenge(
          new MeteredCapabilityChallenge(meteredCapabilityRejected.PaymentRequiredPayload, meteredCapabilityRejected.PaymentRequiredHeader)
          {
            PaymentAuthenticateHeaders = meteredCapabilityRejected.PaymentAuthenticateHeaders,
          },
          meteredCapabilityRejected.Reason,
          meteredCapabilityRejected.ProblemType),
        MeteredCapabilityUnavailable meteredCapabilityUnavailable => MapUnavailable(meteredCapabilityUnavailable),
        _ => new SharedProblemDetails
        {
          Title = "Unexpected payment outcome",
          Status = 500,
          Detail = $"Unhandled outcome type: {meteredCapabilityOutcome.GetType().Name}",
        },
      };
    }

    private Response MapGranted(MeteredCapabilityGranted meteredCapabilityGranted)
    {
      if (!string.IsNullOrWhiteSpace(meteredCapabilityGranted.PaymentResponseHeader))
      {
        PaymentHttpContext.SetPaymentResponseHeader(meteredCapabilityGranted.PaymentResponseHeader);
      }

      if (!string.IsNullOrWhiteSpace(meteredCapabilityGranted.PaymentReceiptHeader))
      {
        PaymentHttpContext.SetPaymentReceiptHeader(meteredCapabilityGranted.PaymentReceiptHeader);
      }

      return new Response(
        "Metered capability delivered.",
        meteredCapabilityGranted.BalanceAfterDebit,
        meteredCapabilityGranted.FundingSource);
    }

    private SharedProblemDetails MapChallenge(MeteredCapabilityChallenge meteredCapabilityChallenge, string? invalidReason, string? problemType)
    {
      PaymentHttpContext.SetPaymentRequiredHeader(meteredCapabilityChallenge.PaymentRequiredHeader);
      PaymentHttpContext.AddPaymentAuthenticateHeaders(meteredCapabilityChallenge.PaymentAuthenticateHeaders);
      bool mpp = meteredCapabilityChallenge.PaymentAuthenticateHeaders.Count > 0;

      SharedProblemDetails sharedProblemDetails = new()
      {
        Type = mpp ? problemType ?? MppProblemTypes.PaymentRequired : null,
        Title = "Payment required",
        Status = 402,
        Detail = string.IsNullOrWhiteSpace(invalidReason)
          ? mpp
            ? "This capability requires prepaid credit, a valid x402 payment, or an MPP Payment-Authorization credential."
            : "This capability requires prepaid credit or a valid x402 payment."
          : mpp
            ? $"Payment rejected: {invalidReason}. Present a valid PAYMENT-SIGNATURE or Payment-Authorization credential, or fund credit."
            : $"Payment rejected: {invalidReason}. Present a valid PAYMENT-SIGNATURE or fund credit.",
      };
      sharedProblemDetails.Extensions["payment"] = true;
      if (!string.IsNullOrWhiteSpace(invalidReason))
      {
        sharedProblemDetails.Extensions["reason"] = invalidReason;
      }

      return sharedProblemDetails;
    }

    private static SharedProblemDetails MapUnavailable(MeteredCapabilityUnavailable meteredCapabilityUnavailable)
    {
      PaymentErrorPayload paymentErrorPayload = meteredCapabilityUnavailable.ToErrorPayload();
      SharedProblemDetails sharedProblemDetails = new()
      {
        Title = "Payment unavailable",
        Status = 503,
        Detail = paymentErrorPayload.Message,
      };
      sharedProblemDetails.Extensions["payment"] = paymentErrorPayload.Payment;
      sharedProblemDetails.Extensions["error"] = paymentErrorPayload.Error;
      sharedProblemDetails.Extensions["ok"] = paymentErrorPayload.Ok;
      return sharedProblemDetails;
    }
  }
}
