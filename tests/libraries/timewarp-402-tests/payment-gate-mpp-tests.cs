#region Purpose
// PaymentGate and MeteredCapabilityGate with MPP beside x402: one challenge carries both rails; either credential pays.
#endregion

#region Design
// Mock facilitator and fake receipt reader only. Without MppOptions (or without an MppRail) the
// gate is the x402 path unchanged: no WWW-Authenticate values. An MPP settlement has no x402
// PAYMENT-RESPONSE and carries the Payment-Receipt value; the metered gate funds then debits
// with the tx hash as the receipt id.
#endregion

namespace PaymentGate_;

internal class Mpp
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Mpp>();

  public static async Task Unpaid_challenge_carries_x402_and_mpp()
  {
    MppFixture mppFixture = new();
    PaymentGate paymentGate = new(new MockFacilitator(), mppFixture.MppRail);

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(MppFixture.Options(), PaymentCredentials(null, null));

    PaymentChallenge paymentChallenge = paymentGateOutcome.ShouldBeOfType<PaymentChallenge>();
    paymentChallenge.PaymentRequiredHeader.ShouldNotBeNullOrWhiteSpace();
    paymentChallenge.PaymentAuthenticateHeaders.Count.ShouldBe(1);
    paymentChallenge.PaymentAuthenticateHeaders[0].ShouldStartWith("Payment id=\"");
    paymentChallenge.PaymentAuthenticateHeaders[0].ShouldContain("method=\"evm\"");
  }

  public static async Task X402_only_options_emit_no_mpp_challenge()
  {
    MppFixture mppFixture = new();
    PaymentGate paymentGate = new(new MockFacilitator(), mppFixture.MppRail);
    PaymentOptions paymentOptions = PaymentOptions.CreateTestnetDefaults(MppFixture.PayTo, "/api/tip");

    PaymentChallenge paymentChallenge = (await paymentGate.EvaluateAsync(paymentOptions, paymentSignatureHeader: null)).ShouldBeOfType<PaymentChallenge>();
    PaymentChallenge noRailPaymentChallenge = (await new PaymentGate(new MockFacilitator()).EvaluateAsync(MppFixture.Options(), paymentSignatureHeader: null)).ShouldBeOfType<PaymentChallenge>();

    paymentChallenge.PaymentAuthenticateHeaders.ShouldBeEmpty();
    noRailPaymentChallenge.PaymentAuthenticateHeaders.ShouldBeEmpty();
  }

  public static async Task Mpp_credential_settles_without_the_facilitator()
  {
    MppFixture mppFixture = new();
    MockFacilitator mockFacilitator = new();
    PaymentGate paymentGate = new(mockFacilitator, mppFixture.MppRail);
    PaymentOptions paymentOptions = MppFixture.Options();
    mppFixture.Receipt(MppFixture.Hash(21));

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(
      paymentOptions,
      PaymentCredentials(null, MppFixture.Credential(mppFixture.Challenge(paymentOptions), MppFixture.Hash(21))));

    PaymentSettled paymentSettled = paymentGateOutcome.ShouldBeOfType<PaymentSettled>();
    paymentSettled.PaymentResponseHeader.ShouldBeEmpty();
    paymentSettled.PaymentReceiptHeader.ShouldNotBeNullOrWhiteSpace();
    paymentSettled.FacilitatorSettleResult.Transaction.ShouldBe(MppFixture.Hash(21));
    paymentSettled.FacilitatorSettleResult.Payer.ShouldBe(MppFixture.Payer);
    mockFacilitator.VerifyCalls.ShouldBe(0);
  }

  public static async Task Rejected_mpp_credential_returns_fresh_challenges_and_problem_type()
  {
    MppFixture mppFixture = new();
    PaymentGate paymentGate = new(new MockFacilitator(), mppFixture.MppRail);

    PaymentGateOutcome paymentGateOutcome = await paymentGate.EvaluateAsync(MppFixture.Options(), PaymentCredentials(null, "Payment !!!"));

    PaymentRejected paymentRejected = paymentGateOutcome.ShouldBeOfType<PaymentRejected>();
    paymentRejected.ProblemType.ShouldBe(MppProblemTypes.MalformedCredential);
    paymentRejected.PaymentRequiredHeader.ShouldNotBeNullOrWhiteSpace();
    paymentRejected.PaymentAuthenticateHeaders.Count.ShouldBe(1);
  }

  public static async Task X402_signature_still_settles_and_rejections_offer_mpp()
  {
    MppFixture mppFixture = new();
    MockFacilitator mockFacilitator = new()
    {
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true },
      FacilitatorSettleResult = new FacilitatorSettleResult { Success = true, Transaction = "0xx402", Network = "eip155:84532" },
    };
    PaymentGate paymentGate = new(mockFacilitator, mppFixture.MppRail);
    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });

    PaymentSettled paymentSettled = (await paymentGate.EvaluateAsync(MppFixture.Options(), signature)).ShouldBeOfType<PaymentSettled>();
    PaymentRejected paymentRejected = (await paymentGate.EvaluateAsync(MppFixture.Options(), "not base64!")).ShouldBeOfType<PaymentRejected>();

    paymentSettled.PaymentResponseHeader.ShouldNotBeNullOrWhiteSpace();
    paymentSettled.PaymentReceiptHeader.ShouldBeNull();
    paymentRejected.ProblemType.ShouldBeNull();
    paymentRejected.PaymentAuthenticateHeaders.Count.ShouldBe(1);
  }

  public static async Task Disabled_is_unavailable_even_with_an_mpp_credential()
  {
    MppFixture mppFixture = new();
    PaymentGate paymentGate = new(new MockFacilitator(), mppFixture.MppRail);
    PaymentOptions paymentOptions = MppFixture.Options() with { Enabled = false };

    (await paymentGate.EvaluateAsync(paymentOptions, PaymentCredentials(null, "Payment abc"))).ShouldBeOfType<PaymentUnavailable>();
  }

  public static async Task Metered_gate_funds_and_debits_from_an_mpp_payment()
  {
    MppFixture mppFixture = new();
    InMemoryCreditLedger inMemoryCreditLedger = new();
    SettlementFundingService settlementFundingService = new(inMemoryCreditLedger, new InMemoryPrincipalStore());
    MeteredCapabilityGate meteredCapabilityGate = new(new PaymentGate(new MockFacilitator(), mppFixture.MppRail), inMemoryCreditLedger, settlementFundingService);
    PaymentOptions paymentOptions = MppFixture.Options(resource: "/api/demo/metered-capability", credentialHeader: MppHeaders.PaymentAuthorization);
    MppChallenge mppChallenge = mppFixture.Challenge(paymentOptions);
    mppFixture.Receipt(MppFixture.Hash(22));
    PrincipalId principalId = PrincipalId.New();

    MeteredCapabilityOutcome meteredCapabilityOutcome = await meteredCapabilityGate.EvaluateAsync(
      principalId,
      paymentOptions,
      PaymentCredentials(null, MppFixture.Credential(mppChallenge, MppFixture.Hash(22))));

    MeteredCapabilityGranted meteredCapabilityGranted = meteredCapabilityOutcome.ShouldBeOfType<MeteredCapabilityGranted>();
    mppChallenge.Header.ShouldBe(MppHeaders.PaymentAuthorization);
    meteredCapabilityGranted.FundingSource.ShouldBe(MeteredCapabilityGranted.FundingPayment);
    meteredCapabilityGranted.BalanceAfterDebit.ShouldBe(0m);
    meteredCapabilityGranted.PaymentReceiptHeader.ShouldNotBeNullOrWhiteSpace();
    meteredCapabilityGranted.PaymentResponseHeader.ShouldBeEmpty();
  }

  public static async Task Metered_challenge_carries_mpp_headers()
  {
    MppFixture mppFixture = new();
    InMemoryCreditLedger inMemoryCreditLedger = new();
    MeteredCapabilityGate meteredCapabilityGate = new(
      new PaymentGate(new MockFacilitator(), mppFixture.MppRail),
      inMemoryCreditLedger,
      new SettlementFundingService(inMemoryCreditLedger, new InMemoryPrincipalStore()));

    MeteredCapabilityOutcome meteredCapabilityOutcome = await meteredCapabilityGate.EvaluateAsync(
      PrincipalId.New(),
      MppFixture.Options(credentialHeader: MppHeaders.PaymentAuthorization),
      PaymentCredentials(null, null));

    MeteredCapabilityChallenge meteredCapabilityChallenge = meteredCapabilityOutcome.ShouldBeOfType<MeteredCapabilityChallenge>();
    meteredCapabilityChallenge.PaymentAuthenticateHeaders.Single().ShouldContain("header=\"Payment-Authorization\"");
  }

  private static PaymentCredentials PaymentCredentials(string? paymentSignatureHeader, string? paymentAuthorization) =>
    new(paymentSignatureHeader, paymentAuthorization);
}
