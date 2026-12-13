#region Purpose
// Credit / debit / balance / idempotent receipt application for InMemoryCreditLedger.
#endregion

namespace CreditLedger_;

internal class InMemoryCreditLedgerTests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<InMemoryCreditLedgerTests>();

  public static async Task Credit_increases_balance()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    PrincipalId principalId = PrincipalId.New();

    decimal balance = await inMemoryCreditLedger.CreditAsync(principalId, 1.25m, "receipt-1");
    balance.ShouldBe(1.25m);
    (await inMemoryCreditLedger.GetBalanceAsync(principalId)).ShouldBe(1.25m);
  }

  public static async Task Credit_is_idempotent_on_receipt_id()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    PrincipalId principalId = PrincipalId.New();

    await inMemoryCreditLedger.CreditAsync(principalId, 1.00m, "same-receipt");
    decimal second = await inMemoryCreditLedger.CreditAsync(principalId, 1.00m, "same-receipt");

    second.ShouldBe(1.00m);
    (await inMemoryCreditLedger.GetBalanceAsync(principalId)).ShouldBe(1.00m);
  }

  public static async Task Debit_reduces_balance()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    PrincipalId principalId = PrincipalId.New();
    await inMemoryCreditLedger.CreditAsync(principalId, 2.00m, "r1");

    decimal after = await inMemoryCreditLedger.DebitAsync(principalId, 0.75m, "op-1");
    after.ShouldBe(1.25m);
  }

  public static async Task Debit_with_an_applied_operation_id_debits_once()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    PrincipalId principalId = PrincipalId.New();
    await inMemoryCreditLedger.CreditAsync(principalId, 1.00m, "r1");

    (await inMemoryCreditLedger.DebitAsync(principalId, 0.40m, "op-once")).ShouldBe(0.60m);
    (await inMemoryCreditLedger.DebitAsync(principalId, 0.40m, "op-once")).ShouldBe(0.60m);
    (await inMemoryCreditLedger.GetBalanceAsync(principalId)).ShouldBe(0.60m);
  }

  public static async Task Insufficient_debit_does_not_use_up_its_operation_id()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    PrincipalId principalId = PrincipalId.New();
    await inMemoryCreditLedger.CreditAsync(principalId, 0.10m, "r1");

    await Should.ThrowAsync<InsufficientCreditException>(() => inMemoryCreditLedger.DebitAsync(principalId, 0.50m, "op-later"));
    await inMemoryCreditLedger.CreditAsync(principalId, 1.00m, "r2");
    (await inMemoryCreditLedger.DebitAsync(principalId, 0.50m, "op-later")).ShouldBe(0.60m);
  }

  public static async Task Debit_fails_closed_when_insufficient()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    PrincipalId principalId = PrincipalId.New();
    await inMemoryCreditLedger.CreditAsync(principalId, 0.10m, "r1");

    InsufficientCreditException insufficientCreditException = await Should.ThrowAsync<InsufficientCreditException>(
      () => inMemoryCreditLedger.DebitAsync(principalId, 1.00m));

    insufficientCreditException.Requested.ShouldBe(1.00m);
    insufficientCreditException.Available.ShouldBe(0.10m);
    (await inMemoryCreditLedger.GetBalanceAsync(principalId)).ShouldBe(0.10m);
  }

  public static async Task Unknown_principal_balance_is_zero()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    (await inMemoryCreditLedger.GetBalanceAsync(PrincipalId.New())).ShouldBe(0m);
  }

  public static async Task Credits_are_isolated_per_principal()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    PrincipalId principalId = PrincipalId.New();
    PrincipalId bPrincipalId = PrincipalId.New();

    await inMemoryCreditLedger.CreditAsync(principalId, 3.00m, "a-1");
    await inMemoryCreditLedger.CreditAsync(bPrincipalId, 1.00m, "b-1");
    await inMemoryCreditLedger.DebitAsync(principalId, 0.50m);

    (await inMemoryCreditLedger.GetBalanceAsync(principalId)).ShouldBe(2.50m);
    (await inMemoryCreditLedger.GetBalanceAsync(bPrincipalId)).ShouldBe(1.00m);
  }

  public static async Task Rejects_non_positive_credit()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    await Should.ThrowAsync<ArgumentOutOfRangeException>(
      () => inMemoryCreditLedger.CreditAsync(PrincipalId.New(), 0m, "r0"));
  }

  public static async Task Rejects_non_positive_debit()
  {
    InMemoryCreditLedger inMemoryCreditLedger = new();
    PrincipalId principalId = PrincipalId.New();
    await inMemoryCreditLedger.CreditAsync(principalId, 1.00m, "r1");
    await Should.ThrowAsync<ArgumentOutOfRangeException>(() => inMemoryCreditLedger.DebitAsync(principalId, -0.01m));
  }
}
