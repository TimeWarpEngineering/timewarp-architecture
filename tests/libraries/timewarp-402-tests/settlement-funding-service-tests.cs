#region Purpose
// SettlementFundingService: settle → credit + Funded; debit does not demote tier.
#endregion

#region Design
// Library-level Identity ↔ 402 composition. Uses InMemoryPrincipalStore + InMemoryCreditLedger.
// Metered gate tests cover the pay-then-fund path; this suite owns tier transition and non-demotion.
#endregion

namespace SettlementFundingService_;

internal class ApplyAsync
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ApplyAsync>();

  public static async Task A_late_settlement_funds_the_surviving_person_once()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
    await inMemoryPrincipalStore.AddPrincipalAsync(sourcePrincipal);
    await inMemoryPrincipalStore.AddPrincipalAsync(targetPrincipal);
    await inMemoryPrincipalStore.MergePrincipalAsync(sourcePrincipal.Id, targetPrincipal.Id);
    InMemoryCreditLedger inMemoryCreditLedger = new();
    SettlementFundingService settlementFundingService = new(inMemoryCreditLedger, inMemoryPrincipalStore);
    await settlementFundingService.ApplyAsync(sourcePrincipal.Id, 10m, "late");
    await settlementFundingService.ApplyAsync(sourcePrincipal.Id, 10m, "late");
    (await inMemoryCreditLedger.GetBalanceAsync(sourcePrincipal.Id)).ShouldBe(0m);
    (await inMemoryCreditLedger.GetBalanceAsync(targetPrincipal.Id)).ShouldBe(10m);
    (await inMemoryPrincipalStore.GetPrincipalAsync(targetPrincipal.Id))!.TrustTier.ShouldBe(TrustTier.Funded);
  }

  public static async Task Credits_ledger_and_promotes_keyed_principal_to_funded()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Principal principal) = await SeedKeyedAgentAsync();
    InMemoryCreditLedger inMemoryCreditLedger = new();
    SettlementFundingService settlementFundingService = new(inMemoryCreditLedger, inMemoryPrincipalStore);

    SettlementFundingResult settlementFundingResult = await settlementFundingService.ApplyAsync(
      principal.Id,
      amount: 0.10m,
      receiptId: "0xsettle-fund-1");

    settlementFundingResult.BalanceAfterCredit.ShouldBe(0.10m);
    settlementFundingResult.PromotedToFunded.ShouldBeTrue();
    (await inMemoryCreditLedger.GetBalanceAsync(principal.Id)).ShouldBe(0.10m);

    Principal? reloadedPrincipal = await inMemoryPrincipalStore.GetPrincipalAsync(principal.Id);
    reloadedPrincipal.ShouldNotBeNull();
    reloadedPrincipal.TrustTier.ShouldBe(TrustTier.Funded);
    reloadedPrincipal.IsFundedAndActive.ShouldBeTrue();
  }

  public static async Task Promotes_provisional_principal_directly_to_funded()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal principal = Principal.Create(PrincipalKind.Agent);
    await inMemoryPrincipalStore.AddPrincipalAsync(principal);

    SettlementFundingService settlementFundingService = new(new InMemoryCreditLedger(), inMemoryPrincipalStore);
    SettlementFundingResult settlementFundingResult = await settlementFundingService.ApplyAsync(
      principal.Id,
      1.00m,
      "0xprovisional-pay");

    settlementFundingResult.PromotedToFunded.ShouldBeTrue();
    (await inMemoryPrincipalStore.GetPrincipalAsync(principal.Id))!.TrustTier.ShouldBe(TrustTier.Funded);
  }

  public static async Task Second_settle_is_idempotent_on_receipt_and_does_not_re_promote()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Principal principal) = await SeedKeyedAgentAsync();
    InMemoryCreditLedger inMemoryCreditLedger = new();
    SettlementFundingService settlementFundingService = new(inMemoryCreditLedger, inMemoryPrincipalStore);
    const string receipt = "0xidempotent-settle";

    SettlementFundingResult firstSettlementFundingResult = await settlementFundingService.ApplyAsync(principal.Id, 0.25m, receipt);
    SettlementFundingResult secondSettlementFundingResult = await settlementFundingService.ApplyAsync(principal.Id, 0.25m, receipt);

    firstSettlementFundingResult.PromotedToFunded.ShouldBeTrue();
    firstSettlementFundingResult.BalanceAfterCredit.ShouldBe(0.25m);
    secondSettlementFundingResult.PromotedToFunded.ShouldBeFalse();
    secondSettlementFundingResult.BalanceAfterCredit.ShouldBe(0.25m);
    (await inMemoryCreditLedger.GetBalanceAsync(principal.Id)).ShouldBe(0.25m);
    (await inMemoryPrincipalStore.GetPrincipalAsync(principal.Id))!.TrustTier.ShouldBe(TrustTier.Funded);
  }

  public static async Task Already_funded_principal_is_credited_without_promotion_flag()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal principal = Principal.Create(PrincipalKind.Agent);
    principal.Promote(TrustTier.Funded);
    await inMemoryPrincipalStore.AddPrincipalAsync(principal);

    SettlementFundingService settlementFundingService = new(new InMemoryCreditLedger(), inMemoryPrincipalStore);
    SettlementFundingResult settlementFundingResult = await settlementFundingService.ApplyAsync(principal.Id, 0.50m, "0xalready-funded");

    settlementFundingResult.PromotedToFunded.ShouldBeFalse();
    settlementFundingResult.BalanceAfterCredit.ShouldBe(0.50m);
    (await inMemoryPrincipalStore.GetPrincipalAsync(principal.Id))!.TrustTier.ShouldBe(TrustTier.Funded);
  }

  public static async Task Quarantined_principal_is_credited_but_not_promoted()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Principal principal) = await SeedKeyedAgentAsync();
    Principal livePrincipal = (await inMemoryPrincipalStore.GetPrincipalAsync(principal.Id))!;
    livePrincipal.Quarantine();
    await inMemoryPrincipalStore.UpdatePrincipalAsync(livePrincipal);

    SettlementFundingService settlementFundingService = new(new InMemoryCreditLedger(), inMemoryPrincipalStore);
    SettlementFundingResult settlementFundingResult = await settlementFundingService.ApplyAsync(livePrincipal.Id, 0.10m, "0xquarantine-pay");

    settlementFundingResult.PromotedToFunded.ShouldBeFalse();
    settlementFundingResult.BalanceAfterCredit.ShouldBe(0.10m);
    Principal? afterPrincipal = await inMemoryPrincipalStore.GetPrincipalAsync(livePrincipal.Id);
    afterPrincipal.ShouldNotBeNull();
    afterPrincipal.TrustTier.ShouldBe(TrustTier.Keyed);
    afterPrincipal.IsQuarantined.ShouldBeTrue();
    afterPrincipal.IsFundedAndActive.ShouldBeFalse();
  }

  public static async Task Missing_principal_still_credits_ledger()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    SettlementFundingService settlementFundingService = new(inMemoryCreditLedger, new InMemoryPrincipalStore());
    PrincipalId orphanPrincipalId = PrincipalId.New();

    SettlementFundingResult settlementFundingResult = await settlementFundingService.ApplyAsync(orphanPrincipalId, 0.10m, "0xorphan-settle");

    settlementFundingResult.PromotedToFunded.ShouldBeFalse();
    settlementFundingResult.BalanceAfterCredit.ShouldBe(0.10m);
    (await inMemoryCreditLedger.GetBalanceAsync(orphanPrincipalId)).ShouldBe(0.10m);
  }

  public static async Task Debit_after_settle_does_not_demote_trust_tier()
  {
    (InMemoryPrincipalStore inMemoryPrincipalStore, Principal principal) = await SeedKeyedAgentAsync();
    InMemoryCreditLedger inMemoryCreditLedger = new();
    SettlementFundingService settlementFundingService = new(inMemoryCreditLedger, inMemoryPrincipalStore);

    await settlementFundingService.ApplyAsync(principal.Id, 0.10m, "0xthen-debit");
    decimal afterDebit = await inMemoryCreditLedger.DebitAsync(principal.Id, 0.10m, "metered-use");

    afterDebit.ShouldBe(0m);
    Principal? reloadedPrincipal = await inMemoryPrincipalStore.GetPrincipalAsync(principal.Id);
    reloadedPrincipal.ShouldNotBeNull();
    reloadedPrincipal.TrustTier.ShouldBe(TrustTier.Funded);
    reloadedPrincipal.IsFundedAndActive.ShouldBeTrue();
  }

  private static async Task<(InMemoryPrincipalStore Store, Principal Principal)> SeedKeyedAgentAsync()
  {
    InMemoryPrincipalStore inMemoryPrincipalStore = new();
    Principal principal = Principal.Create(PrincipalKind.Agent);
    await inMemoryPrincipalStore.AddPrincipalAsync(principal);
    Credential credential = Credential.Create(
      principal.Id,
      CredentialType.AgentKey,
      handle: Guid.NewGuid().ToByteArray(),
      publicMaterial: Guid.NewGuid().ToByteArray());
    await inMemoryPrincipalStore.AddCredentialAsync(credential);

    Principal? keyedPrincipal = await inMemoryPrincipalStore.GetPrincipalAsync(principal.Id);
    keyedPrincipal.ShouldNotBeNull();
    keyedPrincipal.TrustTier.ShouldBe(TrustTier.Keyed);
    return (inMemoryPrincipalStore, keyedPrincipal);
  }
}
