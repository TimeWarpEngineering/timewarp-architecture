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
//
// MPP beside x402 (task 575-007): when the resource has Mpp options and an MppRail is supplied,
// every 402 outcome also carries the MPP challenges (WWW-Authenticate: Payment), so one 402
// offers both rails. A request carrying an MPP credential is verified through the MppRail before
// any x402 signature is looked at (the client chose MPP); an MPP rejection is a 402 with a fresh
// challenge for both rails and the paymentauth.org problem type. An MPP settlement becomes
// PaymentSettled with a synthesized FacilitatorSettleResult (transaction = tx hash, payer = the
// transfer's sender) so the metered and checkout paths fund the ledger the same way, plus the
// Payment-Receipt value. Without Mpp options or an MppRail, behavior is the x402 path unchanged.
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
  private readonly MppRail? MppRail;

  public PaymentGate(IFacilitatorClient facilitatorClient)
    : this(facilitatorClient, mppRail: null)
  {
  }

  public PaymentGate(IFacilitatorClient facilitatorClient, MppRail? mppRail)
  {
    FacilitatorClient = facilitatorClient ?? throw new ArgumentNullException(nameof(facilitatorClient));
    MppRail = mppRail;
  }

  public Task<PaymentGateOutcome> EvaluateAsync(
    PaymentOptions paymentOptions,
    string? paymentSignatureHeader,
    CancellationToken cancellationToken = default) =>
    EvaluateAsync(paymentOptions, new PaymentCredentials(paymentSignatureHeader, null), cancellationToken);

  public IReadOnlyList<string> BuildMppChallengeHeaders(PaymentOptions paymentOptions)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    if (MppRail is null || paymentOptions.MppOptions is null)
    {
      return [];
    }

    return [.. MppRail.BuildChallenges(paymentOptions).Select(static mppChallenge => mppChallenge.ToHeaderValue())];
  }

  public async Task<PaymentGateOutcome> EvaluateAsync(
    PaymentOptions paymentOptions,
    PaymentCredentials paymentCredentials,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    ArgumentNullException.ThrowIfNull(paymentCredentials);
    string? paymentSignatureHeader = paymentCredentials.PaymentSignatureHeader;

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
    IReadOnlyList<string> paymentAuthenticateHeaders = BuildMppChallengeHeaders(paymentOptions);

    if (paymentAuthenticateHeaders.Count > 0 && !string.IsNullOrWhiteSpace(paymentCredentials.PaymentAuthorization))
    {
      return await SettleMppAsync(
        paymentOptions,
        paymentCredentials.PaymentAuthorization,
        challengePaymentRequiredPayload,
        challengeHeader,
        paymentAuthenticateHeaders,
        cancellationToken).ConfigureAwait(false);
    }

    if (string.IsNullOrWhiteSpace(paymentSignatureHeader))
    {
      return new PaymentChallenge(challengePaymentRequiredPayload, challengeHeader)
      {
        PaymentAuthenticateHeaders = paymentAuthenticateHeaders,
      };
    }

    string? signatureJson = PaymentChallengeBuilder.TryDecodeHeaderPayload(paymentSignatureHeader);
    if (signatureJson is null)
    {
      return Rejected("malformed_payment_signature");
    }

    JsonElement paymentPayloadElement;
    try
    {
      using var jsonDocument = JsonDocument.Parse(signatureJson);
      paymentPayloadElement = jsonDocument.RootElement.Clone();
    }
    catch (JsonException)
    {
      return Rejected("malformed_payment_signature_json");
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
      return Rejected(facilitatorVerifyResult.InvalidReason ?? "invalid_payment");
    }

    FacilitatorSettleResult facilitatorSettleResult = await FacilitatorClient
      .SettleAsync(facilitatorPaymentRequest, cancellationToken)
      .ConfigureAwait(false);

    if (!facilitatorSettleResult.Success)
    {
      return Rejected(facilitatorSettleResult.ErrorReason ?? "settle_failed");
    }

    string responseHeader = PaymentChallengeBuilder.EncodeHeaderPayload(facilitatorSettleResult);
    return new PaymentSettled(facilitatorSettleResult, responseHeader);

    PaymentRejected Rejected(string reason) =>
      new(reason, challengePaymentRequiredPayload, challengeHeader)
      {
        PaymentAuthenticateHeaders = paymentAuthenticateHeaders,
      };
  }

  private async Task<PaymentGateOutcome> SettleMppAsync(
    PaymentOptions paymentOptions,
    string paymentAuthorization,
    PaymentRequiredPayload paymentRequiredPayload,
    string paymentRequiredHeader,
    IReadOnlyList<string> paymentAuthenticateHeaders,
    CancellationToken cancellationToken)
  {
    MppRailOutcome mppRailOutcome = await MppRail!
      .VerifyAsync(paymentOptions, paymentAuthorization, cancellationToken)
      .ConfigureAwait(false);

    if (mppRailOutcome is MppRailSettled mppRailSettled)
    {
      FacilitatorSettleResult facilitatorSettleResult = new()
      {
        Success = true,
        Transaction = mppRailSettled.Reference,
        Network = paymentOptions.Network,
        Payer = mppRailSettled.Payer,
      };
      return new PaymentSettled(facilitatorSettleResult, string.Empty)
      {
        PaymentReceiptHeader = mppRailSettled.PaymentReceiptHeader,
      };
    }

    MppRailRejected mppRailRejected = mppRailOutcome as MppRailRejected
      ?? new MppRailRejected(MppProblemTypes.VerificationFailed, "verification_unknown");
    return new PaymentRejected(mppRailRejected.Reason, paymentRequiredPayload, paymentRequiredHeader)
    {
      PaymentAuthenticateHeaders = paymentAuthenticateHeaders,
      ProblemType = mppRailRejected.ProblemType,
    };
  }
}
