#region Purpose
// Library-level voluntary tip path (402 / 503 / 200) with mock facilitator — host tip jar is 104-009.
#endregion

#region Design
// 104-009 tip host is still open; Wave 2 package exit covers the same PaymentGate policy
// against a tip-shaped resource (/api/tip, tip price/description) so CI proves tip economics without
// live chain or the tip host. Residual: host free-route isolation + tip endpoint wiring stay on 009.
#endregion

namespace TipPaymentPath_;

internal class EvaluateAsync
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EvaluateAsync>();

  private const string ValidPayTo = "0x000000000000000000000000000000000000dEaD";

  public static async Task Tip_disabled_is_unavailable_503_not_402()
  {
    PaymentGate paymentGate = new(new MockFacilitator());

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(
      TipOptions() with { Enabled = false },
      paymentSignatureHeader: null);

    PaymentUnavailable paymentUnavailable = paymentGateOutcome.ShouldBeOfType<PaymentUnavailable>();
    paymentUnavailable.PaymentConfigStatus.ShouldBe(PaymentConfigStatus.Disabled);
    PaymentErrorPayload bodyPaymentErrorPayload = paymentUnavailable.ToErrorPayload();
    bodyPaymentErrorPayload.Error.ShouldBe(PaymentConfigEvaluator.ErrorDisabled);
    bodyPaymentErrorPayload.Payment.ShouldBeTrue();
    bodyPaymentErrorPayload.Ok.ShouldBeFalse();
  }

  public static async Task Tip_unpaid_is_challenge_402()
  {
    PaymentGate paymentGate = new(new MockFacilitator());

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(TipOptions(), paymentSignatureHeader: null);

    PaymentChallenge paymentChallenge = paymentGateOutcome.ShouldBeOfType<PaymentChallenge>();
    paymentChallenge.PaymentRequiredPayload.PaymentResource!.Path.ShouldBe("/api/tip");
    paymentChallenge.PaymentRequiredPayload.Accepts[0].Price.ShouldBe("$0.01");
    paymentChallenge.PaymentRequiredPayload.Accepts[0].Description.ShouldBe("Voluntary tip");
    paymentChallenge.PaymentRequiredHeader.ShouldNotBeNullOrWhiteSpace();
  }

  public static async Task Tip_settled_is_success_200_with_payment_response()
  {
    MockFacilitator mockFacilitator = new()
    {
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true },
      FacilitatorSettleResult = new FacilitatorSettleResult
      {
        Success = true,
        Transaction = "0xtip-settle-1",
        Network = "eip155:84532",
        Payer = ValidPayTo,
      },
    };
    PaymentGate paymentGate = new(mockFacilitator);
    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(TipOptions(), signature);

    PaymentSettled paymentSettled = paymentGateOutcome.ShouldBeOfType<PaymentSettled>();
    paymentSettled.FacilitatorSettleResult.Transaction.ShouldBe("0xtip-settle-1");
    paymentSettled.PaymentResponseHeader.ShouldNotBeNullOrWhiteSpace();
    string? responseJson = PaymentChallengeBuilder.TryDecodeHeaderPayload(paymentSettled.PaymentResponseHeader);
    responseJson.ShouldNotBeNull();
    responseJson.ShouldContain("0xtip-settle-1");
    mockFacilitator.VerifyCalls.ShouldBe(1);
    mockFacilitator.SettleCalls.ShouldBe(1);
  }

  public static async Task Tip_rejected_payment_stays_402_with_fresh_challenge()
  {
    MockFacilitator mockFacilitator = new()
    {
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = false, InvalidReason = "tip_invalid" },
    };
    PaymentGate paymentGate = new(mockFacilitator);
    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2 });

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(TipOptions(), signature);

    PaymentRejected paymentRejected = paymentGateOutcome.ShouldBeOfType<PaymentRejected>();
    paymentRejected.Reason.ShouldBe("tip_invalid");
    paymentRejected.PaymentRequiredPayload.PaymentResource!.Path.ShouldBe("/api/tip");
    paymentRejected.PaymentRequiredHeader.ShouldNotBeNullOrWhiteSpace();
  }

  private static PaymentOptions TipOptions() =>
    PaymentOptions.CreateTestnetDefaults(ValidPayTo, "/api/tip", price: "$0.01") with
    {
      Description = "Voluntary tip",
    };
}
