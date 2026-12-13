#region Purpose
// Server-side handlers for the voluntary tip jar: PaymentGate only — no ledger, no agent auth.
#endregion

#region Design
// Maps PaymentGate outcomes to OneOf + payment headers via IPaymentHttpContext:
//   Settled     → 200 thank-you (+ PAYMENT-RESPONSE)
//   Challenge / Rejected → 402 SharedProblemDetails + PAYMENT-REQUIRED
//   Unavailable → 503 SharedProblemDetails (tips_disabled / payment_misconfigured — never 402)
// Free routes never reach this handler. Distinct from metered: never debits ICreditLedger.
// GET (SubmitTip.Query) and POST (SubmitTipPost.Command) share TipPaymentMapper.
//
// Local testnet run:
//   TipOptions:Enabled=true (or TIP_ENABLED=true), TipOptions:PayTo / TIP_PAY_TO = your Base
//   Sepolia receive address, Network eip155:84532, FacilitatorBase https://x402.org/facilitator.
//   curl -si https://localhost:7000/api/tip → 402 + PAYMENT-REQUIRED when enabled unpaid.
//   curl -si https://localhost:7000/api → same (discovery alias, 104-020).
//   Free routes (/, /llms.txt, /auth.md, /api/health, etc.) never 402 from this feature.
//   Optional settle: fund a Sepolia wallet with USDC, present PAYMENT-SIGNATURE via an x402
//   buyer (see timewarp-software tools/tip-buyer) against this host's /api/tip.
//   Discovery: linked from /llms.txt and /auth.md for commerce scanners.
//
// MPP beside x402 (task 575-007): with TipOptions:MppSettings:RpcUri set, the same 402 also carries
// WWW-Authenticate: Payment (method evm, hash credential; plus method lightning with a fresh
// BOLT11 invoice when MppSettings:Lightning is on, task 575-009), Cache-Control: no-store, and the
// paymentauth.org problem type; an Authorization: Payment retry that verifies answers 200 with
// Payment-Receipt instead of PAYMENT-RESPONSE. Without it the x402 responses are unchanged.
#endregion

namespace TimeWarp.Architecture.Features.Tip.Application;

using static TimeWarp.Architecture.Features.Tip.SubmitTip;

public sealed partial class SubmitTip
{
  public class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly PaymentGate PaymentGate;
    private readonly IOptions<TipOptions> Options;
    private readonly IPaymentHttpContext PaymentHttpContext;

    public Handler(
      PaymentGate paymentGate,
      IOptions<TipOptions> options,
      IPaymentHttpContext paymentHttpContext)
    {
      PaymentGate = paymentGate;
      Options = options;
      PaymentHttpContext = paymentHttpContext;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query query,
      CancellationToken cancellationToken)
    {
      return await TipPaymentMapper
        .EvaluateAsync(PaymentGate, Options.Value, PaymentHttpContext, cancellationToken)
        .ConfigureAwait(false);
    }
  }
}

public sealed partial class SubmitTipPost
{
  public class Handler : IRequestHandler<
    TimeWarp.Architecture.Features.Tip.SubmitTipPost.Command,
    OneOf<TimeWarp.Architecture.Features.Tip.SubmitTipPost.Response, SharedProblemDetails>>
  {
    private readonly PaymentGate PaymentGate;
    private readonly IOptions<TipOptions> Options;
    private readonly IPaymentHttpContext PaymentHttpContext;

    public Handler(
      PaymentGate paymentGate,
      IOptions<TipOptions> options,
      IPaymentHttpContext paymentHttpContext)
    {
      PaymentGate = paymentGate;
      Options = options;
      PaymentHttpContext = paymentHttpContext;
    }

    public async ValueTask<OneOf<TimeWarp.Architecture.Features.Tip.SubmitTipPost.Response, SharedProblemDetails>> Handle(
      TimeWarp.Architecture.Features.Tip.SubmitTipPost.Command command,
      CancellationToken cancellationToken)
    {
      OneOf<Response, SharedProblemDetails> outcome = await TipPaymentMapper
        .EvaluateAsync(PaymentGate, Options.Value, PaymentHttpContext, cancellationToken)
        .ConfigureAwait(false);

      return outcome.Match<OneOf<TimeWarp.Architecture.Features.Tip.SubmitTipPost.Response, SharedProblemDetails>>(
        thankYou => new TimeWarp.Architecture.Features.Tip.SubmitTipPost.Response(
          thankYou.Message, thankYou.Amount, thankYou.Network),
        problem => problem);
    }
  }
}

internal static class TipPaymentMapper
{
  public static async Task<OneOf<Response, SharedProblemDetails>> EvaluateAsync(
    PaymentGate paymentGate,
    TipOptions tipOptions,
    IPaymentHttpContext paymentHttpContext,
    CancellationToken cancellationToken)
  {
    var paymentOptions = tipOptions.ToPaymentOptions(paymentHttpContext.PaymentRealm);
    PaymentGateOutcome paymentGateOutcome = await paymentGate
      .EvaluateAsync(paymentOptions, paymentHttpContext.PaymentCredentials, cancellationToken)
      .ConfigureAwait(false);

    return paymentGateOutcome switch
    {
      PaymentSettled paymentSettled => MapSettled(paymentSettled, tipOptions, paymentHttpContext),
      PaymentChallenge paymentChallenge => MapChallenge(paymentChallenge, paymentHttpContext, invalidReason: null, problemType: null),
      PaymentRejected paymentRejected => MapChallenge(
        new PaymentChallenge(paymentRejected.PaymentRequiredPayload, paymentRejected.PaymentRequiredHeader)
        {
          PaymentAuthenticateHeaders = paymentRejected.PaymentAuthenticateHeaders,
        },
        paymentHttpContext,
        paymentRejected.Reason,
        paymentRejected.ProblemType),
      PaymentUnavailable paymentUnavailable => MapUnavailable(paymentUnavailable),
      _ => new SharedProblemDetails
      {
        Title = "Unexpected payment outcome",
        Status = 500,
        Detail = $"Unhandled outcome type: {paymentGateOutcome.GetType().Name}",
      },
    };
  }

  private static Response MapSettled(
    PaymentSettled paymentSettled,
    TipOptions tipOptions,
    IPaymentHttpContext paymentHttpContext)
  {
    if (!string.IsNullOrWhiteSpace(paymentSettled.PaymentResponseHeader))
    {
      paymentHttpContext.SetPaymentResponseHeader(paymentSettled.PaymentResponseHeader);
    }

    if (!string.IsNullOrWhiteSpace(paymentSettled.PaymentReceiptHeader))
    {
      paymentHttpContext.SetPaymentReceiptHeader(paymentSettled.PaymentReceiptHeader);
    }

    return new Response(
      "Thank you for supporting TimeWarp Engineering.",
      tipOptions.Price,
      tipOptions.Network);
  }

  private static SharedProblemDetails MapChallenge(
    PaymentChallenge paymentChallenge,
    IPaymentHttpContext paymentHttpContext,
    string? invalidReason,
    string? problemType)
  {
    paymentHttpContext.SetPaymentRequiredHeader(paymentChallenge.PaymentRequiredHeader);
    paymentHttpContext.AddPaymentAuthenticateHeaders(paymentChallenge.PaymentAuthenticateHeaders);
    bool mpp = paymentChallenge.PaymentAuthenticateHeaders.Count > 0;
    string credential = mpp
      ? "a valid PAYMENT-SIGNATURE (x402) or an Authorization: Payment credential (MPP)"
      : "a valid PAYMENT-SIGNATURE";

    SharedProblemDetails sharedProblemDetails = new()
    {
      Type = mpp ? problemType ?? MppProblemTypes.PaymentRequired : null,
      Title = "Payment required",
      Status = 402,
      Detail = string.IsNullOrWhiteSpace(invalidReason)
        ? $"Voluntary tip: present {credential} to tip. Site content remains free."
        : $"Payment rejected: {invalidReason}. Present {credential} to tip.",
    };
    sharedProblemDetails.Extensions["tip"] = true;
    sharedProblemDetails.Extensions["payment"] = true;
    if (!string.IsNullOrWhiteSpace(invalidReason))
    {
      sharedProblemDetails.Extensions["reason"] = invalidReason;
    }

    return sharedProblemDetails;
  }

  private static SharedProblemDetails MapUnavailable(PaymentUnavailable paymentUnavailable)
  {
    PaymentErrorPayload paymentErrorPayload = paymentUnavailable.ToErrorPayload();
    string error = paymentUnavailable.PaymentConfigStatus == PaymentConfigStatus.Disabled
      ? "tips_disabled"
      : paymentErrorPayload.Error;

    SharedProblemDetails sharedProblemDetails = new()
    {
      Title = "Tips unavailable",
      Status = 503,
      Detail = paymentUnavailable.PaymentConfigStatus == PaymentConfigStatus.Disabled
        ? "Voluntary tips are not enabled on this deployment."
        : paymentErrorPayload.Message,
    };
    sharedProblemDetails.Extensions["tip"] = true;
    sharedProblemDetails.Extensions["payment"] = paymentErrorPayload.Payment;
    sharedProblemDetails.Extensions["error"] = error;
    sharedProblemDetails.Extensions["ok"] = paymentErrorPayload.Ok;
    return sharedProblemDetails;
  }
}
