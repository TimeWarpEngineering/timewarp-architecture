#region Purpose
// Host-agnostic payment gate: disabled/misconfigured → unavailable; unpaid → challenge; paid → verify+settle.
#endregion

#region Design
// FREE ROUTES NEVER 402: this type is only invoked for resources the host has already classified
// as paid. Mounting it globally would reintroduce the tip-jar failure mode (free content returning
// 402). Hosts short-circuit free/discovery paths before calling EvaluateAsync.
//
// Policy order (locked product decision 8 + tip spike):
// 1. !Ready config → PaymentUnavailable HTTP 503 — never emit PAYMENT-REQUIRED
// 2. No / empty PAYMENT-SIGNATURE → PaymentChallenge HTTP 402
// 3. Signature present → facilitator Verify then Settle
// 4. Invalid verify or failed settle → PaymentRejected (402 + challenge for retry)
// 5. Success → PaymentSettled (200 + PAYMENT-RESPONSE)
//
// Payment payload JSON is decoded from the signature header and passed through as JsonElement so
// the library stays chain-scheme agnostic. paymentRequirements is the first accepts entry from the
// challenge (exact scheme) as JSON.
#endregion

namespace TimeWarp.X402;

public sealed class PaymentGate
{
  private static readonly JsonSerializerOptions JsonSerializerOptions = new()
  {
    PropertyNamingPolicy = null,
    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
  };

  private readonly IFacilitatorClient FacilitatorClient;

  public PaymentGate(IFacilitatorClient facilitatorClient)
  {
    FacilitatorClient = facilitatorClient ?? throw new ArgumentNullException(nameof(facilitatorClient));
  }

  public async Task<PaymentGateOutcome> EvaluateAsync(
    PaymentOptions paymentOptions,
    string? paymentSignatureHeader,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);

    PaymentConfigEvaluation paymentConfigEvaluation = PaymentConfigEvaluator.Evaluate(paymentOptions);
    if (paymentConfigEvaluation.PaymentConfigStatus != PaymentConfigStatus.Ready)
    {
      return new PaymentUnavailable(
        paymentConfigEvaluation.PaymentConfigStatus,
        paymentConfigEvaluation.ErrorCode ?? PaymentConfigEvaluator.ErrorMisconfigured,
        paymentConfigEvaluation.Message ?? "Payment is unavailable.");
    }

    (PaymentRequiredPayload challengePaymentRequiredPayload, string challengeHeader) =
      PaymentChallengeBuilder.Build(paymentOptions);

    if (string.IsNullOrWhiteSpace(paymentSignatureHeader))
    {
      return new PaymentChallenge(challengePaymentRequiredPayload, challengeHeader);
    }

    string? signatureJson = PaymentChallengeBuilder.TryDecodeHeaderPayload(paymentSignatureHeader);
    if (signatureJson is null)
    {
      return new PaymentRejected("malformed_payment_signature", challengePaymentRequiredPayload, challengeHeader);
    }

    JsonElement paymentPayloadElement;
    try
    {
      using var jsonDocument = JsonDocument.Parse(signatureJson);
      paymentPayloadElement = jsonDocument.RootElement.Clone();
    }
    catch (JsonException)
    {
      return new PaymentRejected("malformed_payment_signature_json", challengePaymentRequiredPayload, challengeHeader);
    }

    JsonElement requirementsElement = JsonSerializer.SerializeToElement(
      challengePaymentRequiredPayload.Accepts[0],
      JsonSerializerOptions);

    FacilitatorPaymentRequest facilitatorPaymentRequest = new()
    {
      X402Version = paymentOptions.X402Version,
      PaymentPayload = paymentPayloadElement,
      PaymentRequirements = requirementsElement,
    };

    FacilitatorVerifyResult facilitatorVerifyResult = await FacilitatorClient
      .VerifyAsync(facilitatorPaymentRequest, cancellationToken)
      .ConfigureAwait(false);

    if (!facilitatorVerifyResult.IsValid)
    {
      return new PaymentRejected(
        facilitatorVerifyResult.InvalidReason ?? "invalid_payment",
        challengePaymentRequiredPayload,
        challengeHeader);
    }

    FacilitatorSettleResult facilitatorSettleResult = await FacilitatorClient
      .SettleAsync(facilitatorPaymentRequest, cancellationToken)
      .ConfigureAwait(false);

    if (!facilitatorSettleResult.Success)
    {
      return new PaymentRejected(
        facilitatorSettleResult.ErrorReason ?? "settle_failed",
        challengePaymentRequiredPayload,
        challengeHeader);
    }

    string responseHeader = PaymentChallengeBuilder.EncodeHeaderPayload(facilitatorSettleResult);
    return new PaymentSettled(facilitatorSettleResult, responseHeader);
  }
}
