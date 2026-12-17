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
// The MPP challenges are built only when the outcome is a 402 (task 575-009): a lightning
// challenge costs a wallet round trip for its invoice, so a request that settles never makes one.
// Whether a credential goes to the MppRail is decided by the offers (GetOffers, no I/O), so a
// wallet that is down at challenge time does not change how a credential is routed.
//
// Lightning over x402 (task 309): with a LightningExactScheme and LightningExactOptions, every 402
// (challenge or rejection) appends the bip122 exact accept after the eip155 one, so the
// PAYMENT-REQUIRED header offers both and the facilitator path still uses accepts[0]. Like the
// MPP lightning challenge, the invoice is made only when the outcome is a 402. A signature whose
// accepted.network is the configured bip122 network settles through the scheme (NWC
// lookup_invoice on the server's wallet) and never reaches the facilitator; its failure reason
// rides PaymentRejected like a facilitator's. Without the scheme or the options, behavior is the
// x402 path unchanged.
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
  private readonly LightningExactScheme? LightningExactScheme;

  public PaymentGate(IFacilitatorClient facilitatorClient)
    : this(facilitatorClient, mppRail: null)
  {
  }

  public PaymentGate(IFacilitatorClient facilitatorClient, MppRail? mppRail)
    : this(facilitatorClient, mppRail, lightningExactScheme: null)
  {
  }

  public PaymentGate(IFacilitatorClient facilitatorClient, MppRail? mppRail, LightningExactScheme? lightningExactScheme)
  {
    FacilitatorClient = facilitatorClient ?? throw new ArgumentNullException(nameof(facilitatorClient));
    MppRail = mppRail;
    LightningExactScheme = lightningExactScheme;
  }

  public Task<PaymentGateOutcome> EvaluateAsync(
    PaymentOptions paymentOptions,
    string? paymentSignatureHeader,
    CancellationToken cancellationToken = default) =>
    EvaluateAsync(paymentOptions, new PaymentCredentials(paymentSignatureHeader, null), cancellationToken);

  public async Task<IReadOnlyList<string>> BuildMppChallengeHeadersAsync(PaymentOptions paymentOptions, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(paymentOptions);
    if (MppRail is null || paymentOptions.MppOptions is null)
    {
      return [];
    }

    IReadOnlyList<MppChallenge> mppChallenges = await MppRail.BuildChallengesAsync(paymentOptions, cancellationToken).ConfigureAwait(false);
    return [.. mppChallenges.Select(static mppChallenge => mppChallenge.ToHeaderValue())];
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
    bool mppOffered = MppRail is not null && paymentOptions.MppOptions is not null && MppRail.GetOffers(paymentOptions).Count > 0;

    if (mppOffered && !string.IsNullOrWhiteSpace(paymentCredentials.PaymentAuthorization))
    {
      return await SettleMppAsync(
        paymentOptions,
        paymentCredentials.PaymentAuthorization,
        challengePaymentRequiredPayload,
        challengeHeader,
        cancellationToken).ConfigureAwait(false);
    }

    if (string.IsNullOrWhiteSpace(paymentSignatureHeader))
    {
      (PaymentRequiredPayload paymentRequiredPayload, string paymentRequiredHeader) = await WithLightningAcceptAsync(
        paymentOptions, challengePaymentRequiredPayload, challengeHeader, cancellationToken).ConfigureAwait(false);
      return new PaymentChallenge(paymentRequiredPayload, paymentRequiredHeader)
      {
        PaymentAuthenticateHeaders = await BuildMppChallengeHeadersAsync(paymentOptions, cancellationToken).ConfigureAwait(false),
      };
    }

    string? signatureJson = PaymentChallengeBuilder.TryDecodeHeaderPayload(paymentSignatureHeader);
    if (signatureJson is null)
    {
      return await RejectedAsync("malformed_payment_signature").ConfigureAwait(false);
    }

    JsonElement paymentPayloadElement;
    try
    {
      using var jsonDocument = JsonDocument.Parse(signatureJson);
      paymentPayloadElement = jsonDocument.RootElement.Clone();
    }
    catch (JsonException)
    {
      return await RejectedAsync("malformed_payment_signature_json").ConfigureAwait(false);
    }

    if (LightningExactScheme is not null
      && paymentOptions.LightningExactOptions is { IsOfferable: true } lightningExactOptions
      && LightningExactScheme.IsLightningPayload(paymentPayloadElement, lightningExactOptions))
    {
      FacilitatorSettleResult lightningFacilitatorSettleResult = await LightningExactScheme
        .SettleAsync(paymentOptions, paymentPayloadElement, cancellationToken)
        .ConfigureAwait(false);
      return lightningFacilitatorSettleResult.Success
        ? new PaymentSettled(lightningFacilitatorSettleResult, PaymentChallengeBuilder.EncodeHeaderPayload(lightningFacilitatorSettleResult))
        : await RejectedAsync(lightningFacilitatorSettleResult.ErrorReason ?? "settle_failed").ConfigureAwait(false);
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
      return await RejectedAsync(facilitatorVerifyResult.InvalidReason ?? "invalid_payment").ConfigureAwait(false);
    }

    FacilitatorSettleResult facilitatorSettleResult = await FacilitatorClient
      .SettleAsync(facilitatorPaymentRequest, cancellationToken)
      .ConfigureAwait(false);

    if (!facilitatorSettleResult.Success)
    {
      return await RejectedAsync(facilitatorSettleResult.ErrorReason ?? "settle_failed").ConfigureAwait(false);
    }

    string responseHeader = PaymentChallengeBuilder.EncodeHeaderPayload(facilitatorSettleResult);
    return new PaymentSettled(facilitatorSettleResult, responseHeader);

    async Task<PaymentGateOutcome> RejectedAsync(string reason)
    {
      (PaymentRequiredPayload paymentRequiredPayload, string paymentRequiredHeader) = await WithLightningAcceptAsync(
        paymentOptions, challengePaymentRequiredPayload, challengeHeader, cancellationToken).ConfigureAwait(false);
      return new PaymentRejected(reason, paymentRequiredPayload, paymentRequiredHeader)
      {
        PaymentAuthenticateHeaders = await BuildMppChallengeHeadersAsync(paymentOptions, cancellationToken).ConfigureAwait(false),
      };
    }
  }

  private async Task<(PaymentRequiredPayload PaymentRequiredPayload, string PaymentRequiredHeader)> WithLightningAcceptAsync(
    PaymentOptions paymentOptions,
    PaymentRequiredPayload paymentRequiredPayload,
    string paymentRequiredHeader,
    CancellationToken cancellationToken)
  {
    if (LightningExactScheme is null || paymentOptions.LightningExactOptions is not { IsOfferable: true })
    {
      return (paymentRequiredPayload, paymentRequiredHeader);
    }

    PaymentAccept? lightningPaymentAccept = await LightningExactScheme
      .BuildAcceptAsync(paymentOptions, cancellationToken)
      .ConfigureAwait(false);
    return lightningPaymentAccept is null
      ? (paymentRequiredPayload, paymentRequiredHeader)
      : PaymentChallengeBuilder.WithAccept(paymentRequiredPayload, lightningPaymentAccept);
  }

  private async Task<PaymentGateOutcome> SettleMppAsync(
    PaymentOptions paymentOptions,
    string paymentAuthorization,
    PaymentRequiredPayload paymentRequiredPayload,
    string paymentRequiredHeader,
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
    (PaymentRequiredPayload retryPaymentRequiredPayload, string retryPaymentRequiredHeader) = await WithLightningAcceptAsync(
      paymentOptions, paymentRequiredPayload, paymentRequiredHeader, cancellationToken).ConfigureAwait(false);
    return new PaymentRejected(mppRailRejected.Reason, retryPaymentRequiredPayload, retryPaymentRequiredHeader)
    {
      PaymentAuthenticateHeaders = await BuildMppChallengeHeadersAsync(paymentOptions, cancellationToken).ConfigureAwait(false),
      ProblemType = mppRailRejected.ProblemType,
    };
  }
}
