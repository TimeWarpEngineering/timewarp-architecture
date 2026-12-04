#region Purpose
// MeteredCapabilityGate: credit debit, 402 challenge/reject, settle→fund→debit, disabled→503.
#endregion

#region Design
// Host maps Granted→200, Challenge/Rejected→402, Unavailable→503. Free routes never call this gate.
// Mock facilitator only — no live chain (104-012 package exit). SettlementFundingService uses an
// empty principal store in most cases (credit still applies); tier-focused cases seed a Keyed agent.
#endregion

namespace MeteredCapabilityGate_;

internal class EvaluateAsync
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EvaluateAsync>();

  private const string ValidPayTo = "0x000000000000000000000000000000000000dEaD";
  private static readonly PrincipalId PrepaidPrincipalId = PrincipalId.New();

  public static async Task Prepaid_credit_debits_without_facilitator()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    await inMemoryCreditLedger.CreditAsync(PrepaidPrincipalId, 1.00m, "seed-1");
    MockFacilitator mockFacilitator = new();
    MeteredCapabilityGate meteredCapabilityGate = CreateGate(mockFacilitator, inMemoryCreditLedger);

    MeteredCapabilityOutcome meteredCapabilityOutcome = await meteredCapabilityGate.EvaluateAsync(
      PrepaidPrincipalId,
      ReadyOptions(),
      paymentSignatureHeader: null);

    MeteredCapabilityGranted meteredCapabilityGranted = meteredCapabilityOutcome.ShouldBeOfType<MeteredCapabilityGranted>();
    meteredCapabilityGranted.FundingSource.ShouldBe(MeteredCapabilityGranted.FundingCredit);
    meteredCapabilityGranted.BalanceAfterDebit.ShouldBe(0.90m);
    meteredCapabilityGranted.PaymentResponseHeader.ShouldBeNull();
    mockFacilitator.VerifyCalls.ShouldBe(0);
    mockFacilitator.SettleCalls.ShouldBe(0);
    (await inMemoryCreditLedger.GetBalanceAsync(PrepaidPrincipalId)).ShouldBe(0.90m);
  }

  public static async Task Unpaid_without_credit_returns_challenge()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    MeteredCapabilityGate meteredCapabilityGate = CreateGate(new MockFacilitator(), inMemoryCreditLedger);

    MeteredCapabilityOutcome meteredCapabilityOutcome = await meteredCapabilityGate.EvaluateAsync(
      PrincipalId.New(),
      ReadyOptions(),
      paymentSignatureHeader: null);

    MeteredCapabilityChallenge meteredCapabilityChallenge = meteredCapabilityOutcome.ShouldBeOfType<MeteredCapabilityChallenge>();
    meteredCapabilityChallenge.PaymentRequiredHeader.ShouldNotBeNullOrWhiteSpace();
    meteredCapabilityChallenge.PaymentRequiredPayload.Accepts[0].Price.ShouldBe("$0.10");
  }

  public static async Task Valid_payment_settles_credits_then_debits()
  {
    PrincipalId principalId = PrincipalId.New();
    InMemoryCreditLedger inMemoryCreditLedger = new();
    MockFacilitator mockFacilitator = new()
    {
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true },
      FacilitatorSettleResult = new FacilitatorSettleResult
      {
        Success = true,
        Transaction = "0xmetered-settle-1",
        Network = "eip155:84532",
        Payer = ValidPayTo,
      },
    };
    MeteredCapabilityGate meteredCapabilityGate = CreateGate(mockFacilitator, inMemoryCreditLedger);
    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });

    MeteredCapabilityOutcome meteredCapabilityOutcome = await meteredCapabilityGate.EvaluateAsync(
      principalId,
      ReadyOptions(),
      signature);

    MeteredCapabilityGranted meteredCapabilityGranted = meteredCapabilityOutcome.ShouldBeOfType<MeteredCapabilityGranted>();
    meteredCapabilityGranted.FundingSource.ShouldBe(MeteredCapabilityGranted.FundingPayment);
    meteredCapabilityGranted.BalanceAfterDebit.ShouldBe(0m);
    meteredCapabilityGranted.PaymentResponseHeader.ShouldNotBeNullOrWhiteSpace();
    mockFacilitator.VerifyCalls.ShouldBe(1);
    mockFacilitator.SettleCalls.ShouldBe(1);
    (await inMemoryCreditLedger.GetBalanceAsync(principalId)).ShouldBe(0m);
  }

  public static async Task Valid_payment_promotes_principal_to_funded_and_debit_keeps_tier()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal agentPrincipal = Principal.Create(PrincipalKind.Agent);
    await inMemoryPrincipalStore.AddPrincipalAsync(agentPrincipal);
    Credential credential = Credential.Create(
      agentPrincipal.Id,
      CredentialType.AgentKey,
      handle: Guid.NewGuid().ToByteArray(),
      publicMaterial: Guid.NewGuid().ToByteArray());
    await inMemoryPrincipalStore.AddCredentialAsync(credential);
    (await inMemoryPrincipalStore.GetPrincipalAsync(agentPrincipal.Id))!.TrustTier.ShouldBe(TrustTier.Keyed);

    InMemoryCreditLedger inMemoryCreditLedger = new();
    MockFacilitator mockFacilitator = new()
    {
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true },
      FacilitatorSettleResult = new FacilitatorSettleResult
      {
        Success = true,
        Transaction = "0xmetered-fund-tier",
        Network = "eip155:84532",
        Payer = ValidPayTo,
      },
    };
    MeteredCapabilityGate meteredCapabilityGate = CreateGate(mockFacilitator, inMemoryCreditLedger, inMemoryPrincipalStore);
    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });

    MeteredCapabilityOutcome meteredCapabilityOutcome = await meteredCapabilityGate.EvaluateAsync(agentPrincipal.Id, ReadyOptions(), signature);

    meteredCapabilityOutcome.ShouldBeOfType<MeteredCapabilityGranted>();
    (await inMemoryCreditLedger.GetBalanceAsync(agentPrincipal.Id)).ShouldBe(0m);
    Principal? afterPrincipal = await inMemoryPrincipalStore.GetPrincipalAsync(agentPrincipal.Id);
    afterPrincipal.ShouldNotBeNull();
    afterPrincipal.TrustTier.ShouldBe(TrustTier.Funded);
    afterPrincipal.IsFundedAndActive.ShouldBeTrue();
  }

  public static async Task Invalid_payment_returns_rejected_without_ledger_change()
  {
    PrincipalId principalId = PrincipalId.New();
    InMemoryCreditLedger inMemoryCreditLedger = new();
    MockFacilitator mockFacilitator = new()
    {
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = false, InvalidReason = "bad_sig" },
    };
    MeteredCapabilityGate meteredCapabilityGate = CreateGate(mockFacilitator, inMemoryCreditLedger);
    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2 });

    MeteredCapabilityOutcome meteredCapabilityOutcome = await meteredCapabilityGate.EvaluateAsync(principalId, ReadyOptions(), signature);

    MeteredCapabilityRejected meteredCapabilityRejected = meteredCapabilityOutcome.ShouldBeOfType<MeteredCapabilityRejected>();
    meteredCapabilityRejected.Reason.ShouldBe("bad_sig");
    meteredCapabilityRejected.PaymentRequiredHeader.ShouldNotBeNullOrWhiteSpace();
    mockFacilitator.SettleCalls.ShouldBe(0);
    (await inMemoryCreditLedger.GetBalanceAsync(principalId)).ShouldBe(0m);
  }

  public static async Task Disabled_payment_without_credit_returns_unavailable_not_challenge()
  {
    MeteredCapabilityGate meteredCapabilityGate = CreateGate(new MockFacilitator(), new InMemoryCreditLedger());

    MeteredCapabilityOutcome meteredCapabilityOutcome = await meteredCapabilityGate.EvaluateAsync(
      PrincipalId.New(),
      ReadyOptions() with { Enabled = false },
      paymentSignatureHeader: null);

    MeteredCapabilityUnavailable meteredCapabilityUnavailable = meteredCapabilityOutcome.ShouldBeOfType<MeteredCapabilityUnavailable>();
    meteredCapabilityUnavailable.PaymentConfigStatus.ShouldBe(PaymentConfigStatus.Disabled);
    meteredCapabilityUnavailable.ErrorCode.ShouldBe(PaymentConfigEvaluator.ErrorDisabled);
  }

  public static async Task Prepaid_credit_works_when_payment_disabled()
  {
    PrincipalId principalId = PrincipalId.New();
    InMemoryCreditLedger inMemoryCreditLedger = new();
    await inMemoryCreditLedger.CreditAsync(principalId, 0.25m, "seed-disabled");
    MeteredCapabilityGate meteredCapabilityGate = CreateGate(new MockFacilitator(), inMemoryCreditLedger);

    MeteredCapabilityOutcome meteredCapabilityOutcome = await meteredCapabilityGate.EvaluateAsync(
      principalId,
      ReadyOptions() with { Enabled = false },
      paymentSignatureHeader: null);

    MeteredCapabilityGranted meteredCapabilityGranted = meteredCapabilityOutcome.ShouldBeOfType<MeteredCapabilityGranted>();
    meteredCapabilityGranted.FundingSource.ShouldBe(MeteredCapabilityGranted.FundingCredit);
    meteredCapabilityGranted.BalanceAfterDebit.ShouldBe(0.15m);
  }

  public static async Task Invalid_price_returns_unavailable_not_challenge()
  {
    MeteredCapabilityGate meteredCapabilityGate = CreateGate(new MockFacilitator(), new InMemoryCreditLedger());

    MeteredCapabilityOutcome meteredCapabilityOutcome = await meteredCapabilityGate.EvaluateAsync(
      PrincipalId.New(),
      ReadyOptions() with { Price = "not-a-price" },
      paymentSignatureHeader: null);

    MeteredCapabilityUnavailable meteredCapabilityUnavailable = meteredCapabilityOutcome.ShouldBeOfType<MeteredCapabilityUnavailable>();
    meteredCapabilityUnavailable.PaymentConfigStatus.ShouldBe(PaymentConfigStatus.Misconfigured);
    meteredCapabilityUnavailable.ErrorCode.ShouldBe(PaymentConfigEvaluator.ErrorMisconfigured);
  }

  public static async Task Settle_receipt_is_idempotent_on_retry()
  {
    PrincipalId principalId = PrincipalId.New();
    InMemoryCreditLedger inMemoryCreditLedger = new();
    const string tx = "0xmetered-idempotent-tx";
    MockFacilitator mockFacilitator = new()
    {
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true },
      FacilitatorSettleResult = new FacilitatorSettleResult
      {
        Success = true,
        Transaction = tx,
        Network = "eip155:84532",
        Payer = ValidPayTo,
      },
    };
    MeteredCapabilityGate meteredCapabilityGate = CreateGate(mockFacilitator, inMemoryCreditLedger);
    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });

    (await meteredCapabilityGate.EvaluateAsync(principalId, ReadyOptions(), signature))
      .ShouldBeOfType<MeteredCapabilityGranted>();

    await inMemoryCreditLedger.CreditAsync(principalId, 0.10m, tx);
    (await inMemoryCreditLedger.GetBalanceAsync(principalId)).ShouldBe(0m);
  }

  private static MeteredCapabilityGate CreateGate(
    IFacilitatorClient facilitatorClient,
    ICreditLedger creditLedger,
    IPrincipalStore? principalStore = null)
  {
    SettlementFundingService settlementFundingService = new(creditLedger, principalStore ?? new InMemoryPrincipalStore());
    return new MeteredCapabilityGate(new PaymentGate(facilitatorClient), creditLedger, settlementFundingService);
  }

  private static PaymentOptions ReadyOptions() =>
    PaymentOptions.CreateTestnetDefaults(ValidPayTo, "/api/demo/metered-capability");
}
