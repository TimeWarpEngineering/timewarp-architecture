#region Purpose
// MppRail with the evm authorization method: a matching receipt settles once; every wrong fact is a 402 rejection with its problem type.
#endregion

#region Design
// FakeEvmReceiptReader only (no chain in CI). Each case changes one fact of the default receipt
// or challenge: chain, token, recipient, amount, status, confirmations, mined before the
// challenge, replayed hash, expired or tampered challenge, a challenge for another price, a
// legacy hash credential, and a node failure (nothing spent, so a retry can succeed).
#endregion

namespace MppRail_;

internal class VerifyAsync
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<VerifyAsync>();

  public static async Task Unsupported_chains_cannot_offer_or_verify_even_with_an_explicit_token()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    MppChallenge mppChallenge = mppFixture.Challenge(paymentOptions);
    string credential = MppFixture.Credential(mppChallenge);
    foreach (long chainId in new[] { EvmNetworks.BaseMainnetChainId, 987654321L })
    {
      var evmChargeOptions = (EvmChargeOptions)paymentOptions.MppOptions!.Methods.Single();
      PaymentOptions unsupportedPaymentOptions = paymentOptions with
      {
        MppOptions = paymentOptions.MppOptions with { Methods = [evmChargeOptions with { ChainId = chainId }] },
      };
      mppFixture.MppRail.GetOffers(unsupportedPaymentOptions).ShouldBeEmpty();
      (await mppFixture.MppRail.BuildChallengesAsync(unsupportedPaymentOptions)).ShouldBeEmpty();
      ShouldReject(await mppFixture.MppRail.VerifyAsync(unsupportedPaymentOptions, credential), MppProblemTypes.InvalidChallenge, "method_not_offered");
    }
  }

  public static async Task Invalid_proofs_do_not_spend_the_real_payers_transfer()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    MppChallenge mppChallenge = mppFixture.Challenge(paymentOptions);
    string hash = MppFixture.Hash(32);
    mppFixture.Receipt(hash);
    string credential = EvmTestWallet.Credential(mppChallenge, sdk: true);
    MppCredential mppCredential = MppCredential.TryParse(credential, out _)!;
    JsonObject payloadJsonObject = JsonNode.Parse(mppCredential.Payload.GetRawText())!.AsObject();
    foreach (PaymentOptions otherPaymentOptions in new[]
    {
      paymentOptions, MppFixture.Options(resource: "/api/other"), MppFixture.Options(price: "$0.11"),
      paymentOptions with { PayTo = EvmNetworks.BaseMainnetUsdc },
      paymentOptions with { MppOptions = paymentOptions.MppOptions! with { Realm = "other.example" } },
    })
    {
      MppChallenge otherMppChallenge = mppFixture.Challenge(otherPaymentOptions);
      string copied = MppCredential.Encode(otherMppChallenge, payloadJsonObject);
      ShouldReject(await mppFixture.MppRail.VerifyAsync(otherPaymentOptions, copied), MppProblemTypes.VerificationFailed, "invalid_payer_authorization");
    }

    string forged = MppCredential.Encode(mppChallenge, payloadJsonObject, "did:pkh:eip155:84532:" + MppFixture.PayTo);
    string wrong = EvmTestWallet.Credential(mppChallenge, wrongSigner: true);
    payloadJsonObject.Remove("signature");
    foreach (string invalid in new[] { forged, wrong, MppCredential.Encode(mppChallenge, payloadJsonObject) })
    {
      ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, invalid), MppProblemTypes.VerificationFailed, "invalid_payer_authorization");
    }

    mppFixture.MockFacilitator.VerifyCalls.ShouldBe(0);
    (await mppFixture.InMemoryPaymentReferenceStore.IsConsumedAsync("evm:84532:" + hash)).ShouldBeFalse();
    (await mppFixture.MppRail.VerifyAsync(paymentOptions, credential)).ShouldBeOfType<MppRailSettled>();
    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, credential), MppProblemTypes.VerificationFailed, "payment_reference_already_used");
    mppFixture.MockFacilitator.SettleCalls.ShouldBe(1);
  }

  public static async Task Transfer_sender_must_be_the_signer()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    string hash = MppFixture.Hash(33);
    EvmTransactionReceipt evmTransactionReceipt = mppFixture.Receipt(hash);
    EvmLog evmLog = evmTransactionReceipt.Logs.Single();
    mppFixture.FakeEvmReceiptReader.Add(evmTransactionReceipt with
    {
      Logs = [evmLog with { Topics = [evmLog.Topics[0], MppFixture.Topic(EvmNetworks.BaseMainnetUsdc), evmLog.Topics[2]] }],
    });
    string credential = MppFixture.Credential(mppFixture.Challenge(paymentOptions));
    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, credential), MppProblemTypes.VerificationFailed, "payer_mismatch");
    (await mppFixture.InMemoryPaymentReferenceStore.IsConsumedAsync("evm:84532:" + hash)).ShouldBeFalse();
    mppFixture.FakeEvmReceiptReader.Add(evmTransactionReceipt);
    (await mppFixture.MppRail.VerifyAsync(paymentOptions, credential)).ShouldBeOfType<MppRailSettled>();
    mppFixture.MockFacilitator.SettleCalls.ShouldBe(1);
  }

  public static async Task Disconnect_during_submission_preserves_the_transaction_for_retry()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    string credential = MppFixture.Credential(mppFixture.Challenge(paymentOptions));
    mppFixture.Receipt(MppFixture.Hash(34));
    using CancellationTokenSource cancellationTokenSource = new();
    mppFixture.MockFacilitator.OnSettle = cancellationTokenSource.Cancel;

    await Should.ThrowAsync<OperationCanceledException>(() =>
      mppFixture.MppRail.VerifyAsync(paymentOptions, credential, cancellationTokenSource.Token));

    (await mppFixture.MppRail.VerifyAsync(paymentOptions, credential)).ShouldBeOfType<MppRailSettled>();
    mppFixture.MockFacilitator.SettleCalls.ShouldBe(1);
  }

  public static async Task Overlapping_retry_waits_for_the_original_submission()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    string credential = MppFixture.Credential(mppFixture.Challenge(paymentOptions));
    mppFixture.Receipt(MppFixture.Hash(34));
    TaskCompletionSource<FacilitatorSettleResult> settlementTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    mppFixture.MockFacilitator.PendingSettlementTask = settlementTaskCompletionSource.Task;
    using CancellationTokenSource cancellationTokenSource = new();
    Task<MppRailOutcome> originalTask = mppFixture.MppRail.VerifyAsync(paymentOptions, credential, cancellationTokenSource.Token);
    mppFixture.MockFacilitator.SettleCalls.ShouldBe(1);
    cancellationTokenSource.Cancel();
    await Should.ThrowAsync<OperationCanceledException>(() => originalTask.WaitAsync(TimeSpan.FromSeconds(5)));

    Task<MppRailOutcome> retryTask = mppFixture.MppRail.VerifyAsync(paymentOptions, credential);
    retryTask.IsCompleted.ShouldBeFalse();
    settlementTaskCompletionSource.SetResult(mppFixture.MockFacilitator.FacilitatorSettleResult);
    (await retryTask).ShouldBeOfType<MppRailSettled>();
    mppFixture.MockFacilitator.VerifyCalls.ShouldBe(1);
    mppFixture.MockFacilitator.SettleCalls.ShouldBe(1);
  }

  public static async Task Facilitator_failures_identify_the_stage_and_preserve_refusal_reasons()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    string credential = MppFixture.Credential(mppFixture.Challenge(paymentOptions));
    mppFixture.MockFacilitator.OnVerify = () => throw new HttpRequestException();
    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, credential), MppProblemTypes.VerificationFailed, "facilitator_verify_failed");

    mppFixture.MockFacilitator.OnVerify = null;
    mppFixture.MockFacilitator.FacilitatorVerifyResult = new() { IsValid = false, InvalidReason = "insufficient_funds" };
    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, credential), MppProblemTypes.VerificationFailed, "insufficient_funds");
    mppFixture.MockFacilitator.SettleCalls.ShouldBe(0);

    mppFixture.MockFacilitator.FacilitatorVerifyResult = new() { IsValid = true };
    mppFixture.MockFacilitator.FacilitatorSettleResult = new() { Success = false, ErrorReason = "nonce_used" };
    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, credential), MppProblemTypes.VerificationFailed, "nonce_used");

    mppFixture.MockFacilitator.OnSettle = () => throw new HttpRequestException();
    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, credential), MppProblemTypes.VerificationFailed, "settlement_uncertain");
    mppFixture.FakeEvmReceiptReader.ReadCalls.ShouldBe(0);
  }

  public static async Task Matching_transfer_settles_with_receipt()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    MppChallenge mppChallenge = mppFixture.Challenge(paymentOptions);
    mppFixture.Receipt(MppFixture.Hash(1));

    MppRailOutcome mppRailOutcome = await mppFixture.MppRail.VerifyAsync(paymentOptions, MppFixture.Credential(mppChallenge));

    MppRailSettled mppRailSettled = mppRailOutcome.ShouldBeOfType<MppRailSettled>();
    mppRailSettled.Method.ShouldBe("evm");
    mppRailSettled.Reference.ShouldBe(MppFixture.Hash(1));
    mppRailSettled.Payer.ShouldBe(MppFixture.Payer);
    using JsonDocument receiptJsonDocument = MppRail.TryDecodeJson(mppRailSettled.PaymentReceiptHeader)!;
    JsonElement receiptJsonElement = receiptJsonDocument.RootElement;
    receiptJsonElement.GetProperty("status").GetString().ShouldBe("success");
    receiptJsonElement.GetProperty("method").GetString().ShouldBe("evm");
    receiptJsonElement.GetProperty("challengeId").GetString().ShouldBe(mppChallenge.Id);
    receiptJsonElement.GetProperty("reference").GetString().ShouldBe(MppFixture.Hash(1));
    receiptJsonElement.GetProperty("chainId").GetInt64().ShouldBe(84532);
    receiptJsonElement.GetProperty("timestamp").GetString().ShouldBe("2026-12-13T12:00:00Z");
  }

  public static async Task Replayed_authorization_is_refused()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    mppFixture.Receipt(MppFixture.Hash(2));
    string credential = MppFixture.Credential(mppFixture.Challenge(paymentOptions));
    (await mppFixture.MppRail.VerifyAsync(paymentOptions, credential)).ShouldBeOfType<MppRailSettled>();

    string secondCredential = credential;
    MppRailOutcome mppRailOutcome = await mppFixture.MppRail.VerifyAsync(paymentOptions, secondCredential);

    ShouldReject(mppRailOutcome, MppProblemTypes.VerificationFailed, "payment_reference_already_used");
  }

  public static async Task Wrong_chain_is_refused() =>
    await RejectsAsync(mppFixture => mppFixture.Receipt(MppFixture.Hash(3), chainId: EvmNetworks.BaseMainnetChainId), "wrong_chain");

  public static async Task Wrong_token_is_refused() =>
    await RejectsAsync(mppFixture => mppFixture.Receipt(MppFixture.Hash(4), token: EvmNetworks.BaseMainnetUsdc), "token_mismatch");

  public static async Task Wrong_recipient_is_refused() =>
    await RejectsAsync(mppFixture => mppFixture.Receipt(MppFixture.Hash(5), recipient: MppFixture.Payer), "recipient_mismatch");

  public static async Task Short_amount_is_refused() =>
    await RejectsAsync(mppFixture => mppFixture.Receipt(MppFixture.Hash(6), amount: "99999"), "amount_mismatch");

  public static async Task Reverted_transaction_is_refused() =>
    await RejectsAsync(mppFixture => mppFixture.Receipt(MppFixture.Hash(7), succeeded: false), "transaction_failed");

  public static async Task Unconfirmed_transaction_is_refused_and_not_spent()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options() with
    {
      MppOptions = MppFixture.Options().MppOptions! with
      {
        Methods = [((EvmChargeOptions)MppFixture.Options().MppOptions!.Methods[0]) with { Confirmations = 3 }],
      },
    };
    mppFixture.Receipt(MppFixture.Hash(8), blockNumber: 100, latestBlockNumber: 101);
    MppChallenge mppChallenge = mppFixture.Challenge(paymentOptions);

    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, MppFixture.Credential(mppChallenge)), MppProblemTypes.VerificationFailed, "transaction_unconfirmed");

    mppFixture.Receipt(MppFixture.Hash(8), blockNumber: 100, latestBlockNumber: 102);
    (await mppFixture.MppRail.VerifyAsync(paymentOptions, MppFixture.Credential(mppChallenge))).ShouldBeOfType<MppRailSettled>();
  }

  public static async Task Transfer_mined_before_the_challenge_is_refused() =>
    await RejectsAsync(mppFixture => mppFixture.Receipt(MppFixture.Hash(9), minedAfterStart: TimeSpan.FromMinutes(-10)), "transaction_predates_challenge");

  public static async Task Unknown_hash_is_refused() =>
    await RejectsAsync(static _ => { }, "transaction_not_found");

  public static async Task Node_failure_is_refused_and_not_spent()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    mppFixture.Receipt(MppFixture.Hash(11));
    mppFixture.FakeEvmReceiptReader.ThrowOnRead = true;
    string credential = MppFixture.Credential(mppFixture.Challenge(paymentOptions));

    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, credential), MppProblemTypes.VerificationFailed, "receipt_lookup_failed");

    mppFixture.FakeEvmReceiptReader.ThrowOnRead = false;
    (await mppFixture.MppRail.VerifyAsync(paymentOptions, credential)).ShouldBeOfType<MppRailSettled>();
  }

  public static async Task Expired_challenge_is_refused()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    mppFixture.Receipt(MppFixture.Hash(12));
    string credential = MppFixture.Credential(mppFixture.Challenge(paymentOptions));
    mppFixture.ManualTimeProvider.UtcNow = MppFixture.Start.AddMinutes(6);

    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, credential), MppProblemTypes.PaymentExpired, "challenge_expired");
    mppFixture.FakeEvmReceiptReader.ReadCalls.ShouldBe(0);
  }

  public static async Task Tampered_challenge_id_is_refused()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    mppFixture.Receipt(MppFixture.Hash(13));
    MppChallenge mppChallenge = mppFixture.Challenge(paymentOptions);
    MppChallenge cheaperMppChallenge = mppChallenge with { Request = MppRail.EncodeJson(new JsonObject { ["amount"] = "1" }) };

    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, MppCredential.Encode(cheaperMppChallenge, new JsonObject())), MppProblemTypes.InvalidChallenge, "challenge_id_mismatch");
    mppFixture.FakeEvmReceiptReader.ReadCalls.ShouldBe(0);
  }

  public static async Task Challenge_for_another_price_does_not_pay_this_resource()
  {
    MppFixture mppFixture = new();
    MppChallenge cheapMppChallenge = mppFixture.Challenge(MppFixture.Options(price: "$0.01"));
    mppFixture.Receipt(MppFixture.Hash(14), amount: "10000");

    ShouldReject(await mppFixture.MppRail.VerifyAsync(MppFixture.Options(), MppFixture.Credential(cheapMppChallenge)), MppProblemTypes.InvalidChallenge, "request_mismatch");
  }

  public static async Task Payload_that_is_not_authorization_is_refused()
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    string credential = MppCredential.Encode(mppFixture.Challenge(paymentOptions), new JsonObject { ["type"] = "hash", ["hash"] = MppFixture.Hash(15) });

    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, credential), MppProblemTypes.InvalidPayload, "payload_not_supported");
  }

  public static async Task Malformed_credential_is_refused()
  {
    MppFixture mppFixture = new();

    ShouldReject(await mppFixture.MppRail.VerifyAsync(MppFixture.Options(), "Payment %%%"), MppProblemTypes.MalformedCredential, "credential_not_base64url");
  }

  public static Task Offers_list_the_evm_charge_from_the_same_request()
  {
    MppFixture mppFixture = new();

    MppOffer mppOffer = mppFixture.MppRail.GetOffers(MppFixture.Options()).Single();
    MppOffer dynamicMppOffer = mppFixture.MppRail.GetOffers(MppFixture.Options(), dynamicAmount: true).Single();

    mppOffer.ShouldBe(new MppOffer("charge", "evm", "100000", EvmNetworks.BaseSepoliaUsdc, "Paid resource"));
    dynamicMppOffer.Amount.ShouldBeNull();
    mppFixture.MppRail.GetOffers(PaymentOptions.CreateTestnetDefaults(MppFixture.PayTo, "/api/tip")).ShouldBeEmpty();
    return Task.CompletedTask;
  }

  public static Task Base_units_need_an_exact_conversion()
  {
    EvmChargeMethod.ToBaseUnits("$0.10", 6).ShouldBe("100000");
    EvmChargeMethod.ToBaseUnits("$1", 6).ShouldBe("1000000");
    EvmChargeMethod.ToBaseUnits("$0.0000001", 6).ShouldBeNull();
    EvmChargeMethod.ToBaseUnits("free", 6).ShouldBeNull();
    return Task.CompletedTask;
  }

  private static async Task RejectsAsync(Action<MppFixture> arrange, string reason)
  {
    MppFixture mppFixture = new();
    PaymentOptions paymentOptions = MppFixture.Options();
    arrange(mppFixture);
    string credential = MppFixture.Credential(mppFixture.Challenge(paymentOptions));

    ShouldReject(await mppFixture.MppRail.VerifyAsync(paymentOptions, credential), MppProblemTypes.VerificationFailed, reason);
    string hash = mppFixture.MockFacilitator.FacilitatorSettleResult.Transaction;
    (await mppFixture.InMemoryPaymentReferenceStore.IsConsumedAsync("evm:84532:" + hash)).ShouldBeFalse();
  }

  private static void ShouldReject(MppRailOutcome mppRailOutcome, string problemType, string reason)
  {
    MppRailRejected mppRailRejected = mppRailOutcome.ShouldBeOfType<MppRailRejected>();
    mppRailRejected.ProblemType.ShouldBe(problemType);
    mppRailRejected.Reason.ShouldBe(reason);
  }
}
