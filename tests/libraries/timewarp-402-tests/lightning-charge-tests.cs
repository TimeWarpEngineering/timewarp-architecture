#region Purpose
// The MPP lightning method on MppRail and PaymentGate with a fake NWC wallet: per-challenge invoice, preimage verify, consume-once, receipt, and a wallet outage that leaves the other rails offered.
#endregion

#region Design
// LightningFixture wires the real NwcClient to FakeNwcRelay (no relay in CI) and offers evm and
// lightning on one resource at 100 sats. The fake wallet keeps each invoice's preimage, so a test
// pays by reading Preimages[paymentHash], which is what a Lightning client learns by paying.
// Each case changes one fact: a wrong, reused, or malformed preimage, a challenge for another
// price, a tampered payment hash, an expired challenge, and a wallet that is down or issues an
// invoice that disagrees with the price or network.
#endregion

namespace LightningCharge_;

internal sealed class LightningFixture
{
  public const string Relay = "wss://relay.example.test";

  public LightningFixture()
  {
    ManualTimeProvider = new ManualTimeProvider(MppFixture.Start);
    FakeNwcRelay = new FakeNwcRelay(ManualTimeProvider);
    NwcClient nwcClient = new(FakeNwcRelay, ManualTimeProvider)
    {
      RequestTimeout = TimeSpan.FromMilliseconds(400),
      InfoTimeout = TimeSpan.FromMilliseconds(200),
    };
    MppRail = new MppRail(
      [new EvmChargeMethod(new FakeEvmReceiptReader(), new MockFacilitator(), ManualTimeProvider), new LightningChargeMethod(nwcClient)],
      MppChallengeBinder.FromSecret("unit-test-binding-secret"),
      new InMemoryPaymentReferenceStore(),
      ManualTimeProvider);
  }

  public ManualTimeProvider ManualTimeProvider { get; }

  public FakeNwcRelay FakeNwcRelay { get; }

  public MppRail MppRail { get; }

  public static PaymentOptions Options(long amountSats = 100, string network = LightningChargeOptions.Mainnet)
  {
    PaymentOptions evmPaymentOptions = MppFixture.Options();
    return evmPaymentOptions with
    {
      MppOptions = evmPaymentOptions.MppOptions! with
      {
        Methods =
        [
          .. evmPaymentOptions.MppOptions.Methods,
          new LightningChargeOptions
          {
            NwcConnection = NwcConnection.Parse(FakeNwcRelay.ConnectionString(Relay)),
            AmountSats = amountSats,
            Network = network,
          },
        ],
      },
    };
  }

  public static string Credential(MppChallenge mppChallenge, string preimage) =>
    MppCredential.Encode(mppChallenge, new JsonObject { ["preimage"] = preimage });

  public static string PaymentHash(MppChallenge mppChallenge)
  {
    using JsonDocument requestJsonDocument = MppRail.TryDecodeJson(mppChallenge.Request)!;
    return requestJsonDocument.RootElement.GetProperty("methodDetails").GetProperty("paymentHash").GetString()!;
  }

  public async Task<MppChallenge> ChallengeAsync(PaymentOptions paymentOptions) =>
    (await MppRail.BuildChallengesAsync(paymentOptions)).Single(static mppChallenge => mppChallenge.Method == LightningChargeOptions.MethodName);

  public string Preimage(MppChallenge mppChallenge) => FakeNwcRelay.Preimages[PaymentHash(mppChallenge)];

  public int InvoiceCount() => FakeNwcRelay.RequestConcurrentQueue.Count(static request => request.Method == "make_invoice");
}

internal class Rail
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Rail>();

  public static async Task Challenge_carries_a_fresh_bolt11_beside_evm()
  {
    LightningFixture lightningFixture = new();
    PaymentOptions paymentOptions = LightningFixture.Options();

    IReadOnlyList<MppChallenge> mppChallenges = await lightningFixture.MppRail.BuildChallengesAsync(paymentOptions);

    mppChallenges.Select(static mppChallenge => mppChallenge.Method).ShouldBe(["evm", "lightning"]);
    MppChallenge mppChallenge = mppChallenges[1];
    mppChallenge.Expires.ShouldBe("2026-12-13T12:05:00Z");
    using JsonDocument requestJsonDocument = MppRail.TryDecodeJson(mppChallenge.Request)!;
    JsonElement requestJsonElement = requestJsonDocument.RootElement;
    requestJsonElement.GetProperty("amount").GetString().ShouldBe("100");
    requestJsonElement.GetProperty("currency").GetString().ShouldBe("sat");
    requestJsonElement.GetProperty("externalId").GetString().ShouldBe("/api/tip");
    JsonElement methodDetailsJsonElement = requestJsonElement.GetProperty("methodDetails");
    methodDetailsJsonElement.GetProperty("network").GetString().ShouldBe("mainnet");
    Bolt11Invoice bolt11Invoice = Bolt11Invoice.TryParse(methodDetailsJsonElement.GetProperty("invoice").GetString()).ShouldNotBeNull();
    bolt11Invoice.AmountMsats.ShouldBe(100_000);
    bolt11Invoice.PaymentHash.ShouldBe(methodDetailsJsonElement.GetProperty("paymentHash").GetString());
    bolt11Invoice.ExpiresAt.ShouldBeGreaterThanOrEqualTo(MppFixture.Start.AddMinutes(5));

    MppChallenge secondMppChallenge = await lightningFixture.ChallengeAsync(paymentOptions);
    LightningFixture.PaymentHash(secondMppChallenge).ShouldNotBe(LightningFixture.PaymentHash(mppChallenge));
    secondMppChallenge.Id.ShouldNotBe(mppChallenge.Id);
  }

  public static async Task Offers_list_lightning_without_calling_the_wallet()
  {
    LightningFixture lightningFixture = new();

    IReadOnlyList<MppOffer> mppOffers = lightningFixture.MppRail.GetOffers(LightningFixture.Options());

    MppOffer mppOffer = mppOffers.Single(static mppOffer => mppOffer.Method == "lightning");
    mppOffer.Intent.ShouldBe("charge");
    mppOffer.Amount.ShouldBe("100");
    mppOffer.Currency.ShouldBe("sat");
    lightningFixture.FakeNwcRelay.ConnectionConcurrentQueue.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Correct_preimage_settles_once_with_receipt()
  {
    LightningFixture lightningFixture = new();
    PaymentOptions paymentOptions = LightningFixture.Options();
    MppChallenge mppChallenge = await lightningFixture.ChallengeAsync(paymentOptions);
    string preimage = lightningFixture.Preimage(mppChallenge);
    string credential = LightningFixture.Credential(mppChallenge, preimage);

    MppRailSettled mppRailSettled = (await lightningFixture.MppRail.VerifyAsync(paymentOptions, credential)).ShouldBeOfType<MppRailSettled>();

    mppRailSettled.Method.ShouldBe("lightning");
    mppRailSettled.Reference.ShouldBe(LightningFixture.PaymentHash(mppChallenge));
    mppRailSettled.Payer.ShouldBeNull();
    mppRailSettled.PaymentReceiptHeader.ShouldNotContain(preimage);
    using (JsonDocument receiptJsonDocument = MppRail.TryDecodeJson(mppRailSettled.PaymentReceiptHeader)!)
    {
      JsonElement receiptJsonElement = receiptJsonDocument.RootElement;
      receiptJsonElement.GetProperty("method").GetString().ShouldBe("lightning");
      receiptJsonElement.GetProperty("challengeId").GetString().ShouldBe(mppChallenge.Id);
      receiptJsonElement.GetProperty("reference").GetString().ShouldBe(LightningFixture.PaymentHash(mppChallenge));
      receiptJsonElement.GetProperty("status").GetString().ShouldBe("success");
      receiptJsonElement.GetProperty("timestamp").GetString().ShouldBe("2026-12-13T12:00:00Z");
      receiptJsonElement.EnumerateObject().Select(static memberJsonProperty => memberJsonProperty.Name).Order(StringComparer.Ordinal)
        .ShouldBe(["challengeId", "method", "reference", "status", "timestamp"]);
    }

    MppRailRejected mppRailRejected = (await lightningFixture.MppRail.VerifyAsync(paymentOptions, credential)).ShouldBeOfType<MppRailRejected>();
    mppRailRejected.ProblemType.ShouldBe(MppProblemTypes.VerificationFailed);
    mppRailRejected.Reason.ShouldBe("payment_reference_already_used");
  }

  public static async Task Wrong_preimage_is_invalid_preimage_and_spends_nothing()
  {
    LightningFixture lightningFixture = new();
    PaymentOptions paymentOptions = LightningFixture.Options();
    MppChallenge mppChallenge = await lightningFixture.ChallengeAsync(paymentOptions);

    MppRailRejected mppRailRejected = (await lightningFixture.MppRail.VerifyAsync(paymentOptions, LightningFixture.Credential(mppChallenge, new string('a', 64))))
      .ShouldBeOfType<MppRailRejected>();

    mppRailRejected.ProblemType.ShouldBe(MppProblemTypes.LightningInvalidPreimage);
    mppRailRejected.Reason.ShouldBe("preimage_mismatch");
    (await lightningFixture.MppRail.VerifyAsync(paymentOptions, LightningFixture.Credential(mppChallenge, lightningFixture.Preimage(mppChallenge))))
      .ShouldBeOfType<MppRailSettled>();
  }

  public static async Task Malformed_preimage_is_malformed_credential()
  {
    LightningFixture lightningFixture = new();
    PaymentOptions paymentOptions = LightningFixture.Options();
    MppChallenge mppChallenge = await lightningFixture.ChallengeAsync(paymentOptions);
    string preimage = lightningFixture.Preimage(mppChallenge);

    foreach (string malformed in new[] { preimage.ToUpperInvariant(), preimage[1..], preimage + "00", "" })
    {
      MppRailRejected mppRailRejected = (await lightningFixture.MppRail.VerifyAsync(paymentOptions, LightningFixture.Credential(mppChallenge, malformed)))
        .ShouldBeOfType<MppRailRejected>();
      mppRailRejected.ProblemType.ShouldBe(MppProblemTypes.LightningMalformedCredential, malformed);
    }

    MppRailRejected missingMppRailRejected = (await lightningFixture.MppRail.VerifyAsync(paymentOptions, MppCredential.Encode(mppChallenge, new JsonObject { ["hash"] = preimage })))
      .ShouldBeOfType<MppRailRejected>();
    missingMppRailRejected.ProblemType.ShouldBe(MppProblemTypes.LightningMalformedCredential);
  }

  public static async Task Challenge_for_another_price_does_not_pay_here()
  {
    LightningFixture lightningFixture = new();
    MppChallenge cheapMppChallenge = await lightningFixture.ChallengeAsync(LightningFixture.Options(amountSats: 1));

    MppRailRejected mppRailRejected = (await lightningFixture.MppRail.VerifyAsync(LightningFixture.Options(), LightningFixture.Credential(cheapMppChallenge, lightningFixture.Preimage(cheapMppChallenge))))
      .ShouldBeOfType<MppRailRejected>();

    mppRailRejected.ProblemType.ShouldBe(MppProblemTypes.InvalidChallenge);
    mppRailRejected.Reason.ShouldBe("request_mismatch");
  }

  public static async Task Tampered_payment_hash_breaks_the_binding()
  {
    LightningFixture lightningFixture = new();
    PaymentOptions paymentOptions = LightningFixture.Options();
    MppChallenge mppChallenge = await lightningFixture.ChallengeAsync(paymentOptions);
    byte[] preimage = new byte[32];
    JsonObject requestJsonObject = JsonNode.Parse(Base64Url.DecodeFromChars(mppChallenge.Request))!.AsObject();
    requestJsonObject["methodDetails"]!["paymentHash"] = Convert.ToHexStringLower(SHA256.HashData(preimage));
    MppChallenge tamperedMppChallenge = mppChallenge with { Request = MppRail.EncodeJson(requestJsonObject) };

    MppRailRejected mppRailRejected = (await lightningFixture.MppRail.VerifyAsync(paymentOptions, LightningFixture.Credential(tamperedMppChallenge, Convert.ToHexStringLower(preimage))))
      .ShouldBeOfType<MppRailRejected>();

    mppRailRejected.Reason.ShouldBe("challenge_id_mismatch");
  }

  public static async Task Expired_challenge_is_payment_expired()
  {
    LightningFixture lightningFixture = new();
    PaymentOptions paymentOptions = LightningFixture.Options();
    MppChallenge mppChallenge = await lightningFixture.ChallengeAsync(paymentOptions);
    lightningFixture.ManualTimeProvider.UtcNow = MppFixture.Start.AddMinutes(6);

    MppRailRejected mppRailRejected = (await lightningFixture.MppRail.VerifyAsync(paymentOptions, LightningFixture.Credential(mppChallenge, lightningFixture.Preimage(mppChallenge))))
      .ShouldBeOfType<MppRailRejected>();

    mppRailRejected.ProblemType.ShouldBe(MppProblemTypes.PaymentExpired);
  }

  public static async Task Wallet_down_leaves_lightning_out_and_keeps_evm()
  {
    LightningFixture lightningFixture = new();
    lightningFixture.FakeNwcRelay.DownRelays.Add(LightningFixture.Relay);

    IReadOnlyList<MppChallenge> mppChallenges = await lightningFixture.MppRail.BuildChallengesAsync(LightningFixture.Options());

    mppChallenges.Select(static mppChallenge => mppChallenge.Method).ShouldBe(["evm"]);
  }

  public static async Task Invoice_that_disagrees_with_the_offer_is_left_out()
  {
    LightningFixture wrongAmountLightningFixture = new();
    wrongAmountLightningFixture.FakeNwcRelay.AmountOverrideMsats = 99_000;
    LightningFixture wrongNetworkLightningFixture = new();
    wrongNetworkLightningFixture.FakeNwcRelay.CurrencyPrefix = "tbs";

    (await wrongAmountLightningFixture.MppRail.BuildChallengesAsync(LightningFixture.Options())).Select(static mppChallenge => mppChallenge.Method).ShouldBe(["evm"]);
    (await wrongNetworkLightningFixture.MppRail.BuildChallengesAsync(LightningFixture.Options())).Select(static mppChallenge => mppChallenge.Method).ShouldBe(["evm"]);
    (await wrongNetworkLightningFixture.MppRail.BuildChallengesAsync(LightningFixture.Options(network: "signet"))).Select(static mppChallenge => mppChallenge.Method).ShouldBe(["evm", "lightning"]);
  }
}

internal class Gate
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Gate>();

  public static async Task Wallet_down_402_still_offers_x402_and_evm()
  {
    LightningFixture lightningFixture = new();
    lightningFixture.FakeNwcRelay.DownRelays.Add(LightningFixture.Relay);
    PaymentGate paymentGate = new(new MockFacilitator(), lightningFixture.MppRail);

    PaymentChallenge paymentChallenge = (await paymentGate.EvaluateAsync(LightningFixture.Options(), new PaymentCredentials(null, null))).ShouldBeOfType<PaymentChallenge>();

    paymentChallenge.PaymentRequiredHeader.ShouldNotBeNullOrWhiteSpace();
    paymentChallenge.PaymentAuthenticateHeaders.Single().ShouldContain("method=\"evm\"");
  }

  public static async Task Lightning_credential_settles_without_a_new_invoice()
  {
    LightningFixture lightningFixture = new();
    PaymentGate paymentGate = new(new MockFacilitator(), lightningFixture.MppRail);
    PaymentOptions paymentOptions = LightningFixture.Options();
    PaymentChallenge paymentChallenge = (await paymentGate.EvaluateAsync(paymentOptions, new PaymentCredentials(null, null))).ShouldBeOfType<PaymentChallenge>();
    paymentChallenge.PaymentAuthenticateHeaders.Count.ShouldBe(2);
    paymentChallenge.PaymentAuthenticateHeaders[1].ShouldContain("method=\"lightning\"");
    lightningFixture.InvoiceCount().ShouldBe(1);
    MppChallenge mppChallenge = await lightningFixture.ChallengeAsync(paymentOptions);

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(
      paymentOptions,
      new PaymentCredentials(null, LightningFixture.Credential(mppChallenge, lightningFixture.Preimage(mppChallenge))));

    PaymentSettled paymentSettled = paymentGateOutcome.ShouldBeOfType<PaymentSettled>();
    paymentSettled.PaymentResponseHeader.ShouldBeEmpty();
    paymentSettled.PaymentReceiptHeader.ShouldNotBeNullOrWhiteSpace();
    paymentSettled.FacilitatorSettleResult.Transaction.ShouldBe(LightningFixture.PaymentHash(mppChallenge));
    lightningFixture.InvoiceCount().ShouldBe(2);
  }

  public static async Task Rejected_lightning_credential_gets_a_fresh_challenge()
  {
    LightningFixture lightningFixture = new();
    PaymentGate paymentGate = new(new MockFacilitator(), lightningFixture.MppRail);
    PaymentOptions paymentOptions = LightningFixture.Options();
    MppChallenge mppChallenge = await lightningFixture.ChallengeAsync(paymentOptions);

    PaymentRejected paymentRejected = (await paymentGate.EvaluateAsync(paymentOptions, new PaymentCredentials(null, LightningFixture.Credential(mppChallenge, new string('b', 64)))))
      .ShouldBeOfType<PaymentRejected>();

    paymentRejected.ProblemType.ShouldBe(MppProblemTypes.LightningInvalidPreimage);
    paymentRejected.PaymentAuthenticateHeaders.Count.ShouldBe(2);
    paymentRejected.PaymentRequiredHeader.ShouldNotBeNullOrWhiteSpace();
  }
}
