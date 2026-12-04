#region Purpose
// PaymentGate outcomes with a mock facilitator: 503 unavailable, 402 challenge/reject, 200 settle.
#endregion

#region Design
// Hosts map Unavailable→503, Challenge/Rejected→402, Settled→200. Free routes never call the gate.
// No live chain: MockFacilitator only. Tip resource path is exercised here and in tip-payment-path-tests.
#endregion

namespace PaymentGate_;

internal class EvaluateAsync
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EvaluateAsync>();

  private const string ValidPayTo = "0x000000000000000000000000000000000000dEaD";

  public static async Task Disabled_returns_unavailable_not_challenge()
  {
    PaymentGate paymentGate = new(new MockFacilitator());
    PaymentOptions paymentOptions = ReadyOptions() with { Enabled = false };

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(paymentOptions, paymentSignatureHeader: null);

    paymentGateOutcome.ShouldBeOfType<PaymentUnavailable>();
    var paymentUnavailable = (PaymentUnavailable)paymentGateOutcome;
    paymentUnavailable.PaymentConfigStatus.ShouldBe(PaymentConfigStatus.Disabled);
    paymentUnavailable.ToErrorPayload().Error.ShouldBe(PaymentConfigEvaluator.ErrorDisabled);
    paymentUnavailable.ToErrorPayload().Payment.ShouldBeTrue();
  }

  public static async Task Misconfigured_returns_unavailable_not_challenge()
  {
    PaymentGate paymentGate = new(new MockFacilitator());
    PaymentOptions paymentOptions = ReadyOptions() with { PayTo = "0x0000000000000000000000000000000000000000" };

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(paymentOptions, paymentSignatureHeader: null);

    PaymentUnavailable paymentUnavailable = paymentGateOutcome.ShouldBeOfType<PaymentUnavailable>();
    paymentUnavailable.PaymentConfigStatus.ShouldBe(PaymentConfigStatus.Misconfigured);
    paymentUnavailable.ErrorCode.ShouldBe(PaymentConfigEvaluator.ErrorMisconfigured);
  }

  public static async Task Unpaid_returns_challenge_with_payment_required_header()
  {
    PaymentGate paymentGate = new(new MockFacilitator());
    PaymentOptions paymentOptions = ReadyOptions();

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(paymentOptions, paymentSignatureHeader: null);

    paymentGateOutcome.ShouldBeOfType<PaymentChallenge>();
    var paymentChallenge = (PaymentChallenge)paymentGateOutcome;
    paymentChallenge.PaymentRequiredHeader.ShouldNotBeNullOrWhiteSpace();
    paymentChallenge.PaymentRequiredPayload.Accepts.Count.ShouldBe(1);
    paymentChallenge.PaymentRequiredPayload.Accepts[0].PayTo.ShouldBe(ValidPayTo);
    paymentChallenge.PaymentRequiredPayload.Accepts[0].Scheme.ShouldBe("exact");
    paymentChallenge.PaymentRequiredPayload.PaymentResource!.Path.ShouldBe("/api/tip");

    string? json = PaymentChallengeBuilder.TryDecodeHeaderPayload(paymentChallenge.PaymentRequiredHeader);
    json.ShouldNotBeNull();
    json.ShouldContain("accepts");
  }

  public static async Task Valid_signature_and_facilitator_returns_settled()
  {
    MockFacilitator mockFacilitator = new()
    {
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true },
      FacilitatorSettleResult = new FacilitatorSettleResult
      {
        Success = true,
        Transaction = "0xabc123settled",
        Network = "eip155:84532",
        Payer = ValidPayTo,
      },
    };
    PaymentGate paymentGate = new(mockFacilitator);
    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(ReadyOptions(), signature);

    paymentGateOutcome.ShouldBeOfType<PaymentSettled>();
    var paymentSettled = (PaymentSettled)paymentGateOutcome;
    paymentSettled.FacilitatorSettleResult.Transaction.ShouldBe("0xabc123settled");
    paymentSettled.PaymentResponseHeader.ShouldNotBeNullOrWhiteSpace();
    mockFacilitator.VerifyCalls.ShouldBe(1);
    mockFacilitator.SettleCalls.ShouldBe(1);
    mockFacilitator.LastVerifyFacilitatorPaymentRequest.ShouldNotBeNull();
    mockFacilitator.LastSettleFacilitatorPaymentRequest.ShouldNotBeNull();
  }

  public static async Task Invalid_verify_returns_rejected_with_challenge()
  {
    MockFacilitator mockFacilitator = new()
    {
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = false, InvalidReason = "invalid_payload" },
    };
    PaymentGate paymentGate = new(mockFacilitator);
    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2 });

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(ReadyOptions(), signature);

    paymentGateOutcome.ShouldBeOfType<PaymentRejected>();
    var paymentRejected = (PaymentRejected)paymentGateOutcome;
    paymentRejected.Reason.ShouldBe("invalid_payload");
    paymentRejected.PaymentRequiredHeader.ShouldNotBeNullOrWhiteSpace();
    mockFacilitator.SettleCalls.ShouldBe(0);
  }

  public static async Task Failed_settle_after_valid_verify_returns_rejected()
  {
    MockFacilitator mockFacilitator = new()
    {
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true },
      FacilitatorSettleResult = new FacilitatorSettleResult
      {
        Success = false,
        ErrorReason = "insufficient_funds",
        Network = "eip155:84532",
      },
    };
    PaymentGate paymentGate = new(mockFacilitator);
    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(ReadyOptions(), signature);

    PaymentRejected paymentRejected = paymentGateOutcome.ShouldBeOfType<PaymentRejected>();
    paymentRejected.Reason.ShouldBe("insufficient_funds");
    paymentRejected.PaymentRequiredHeader.ShouldNotBeNullOrWhiteSpace();
    mockFacilitator.VerifyCalls.ShouldBe(1);
    mockFacilitator.SettleCalls.ShouldBe(1);
  }

  public static async Task Malformed_signature_header_returns_rejected()
  {
    MockFacilitator mockFacilitator = new();
    PaymentGate paymentGate = new(mockFacilitator);

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(ReadyOptions(), "%%%not-base64%%%");

    PaymentRejected paymentRejected = paymentGateOutcome.ShouldBeOfType<PaymentRejected>();
    paymentRejected.Reason.ShouldBe("malformed_payment_signature");
    mockFacilitator.VerifyCalls.ShouldBe(0);
    mockFacilitator.SettleCalls.ShouldBe(0);
  }

  public static async Task Malformed_signature_json_returns_rejected()
  {
    MockFacilitator mockFacilitator = new();
    PaymentGate paymentGate = new(mockFacilitator);
    string notJson = Convert.ToBase64String(Encoding.UTF8.GetBytes("not-json{"));

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(ReadyOptions(), notJson);

    PaymentRejected paymentRejected = paymentGateOutcome.ShouldBeOfType<PaymentRejected>();
    paymentRejected.Reason.ShouldBe("malformed_payment_signature_json");
    mockFacilitator.VerifyCalls.ShouldBe(0);
  }

  private static PaymentOptions ReadyOptions() =>
    PaymentOptions.CreateTestnetDefaults(ValidPayTo, "/api/tip");
}
