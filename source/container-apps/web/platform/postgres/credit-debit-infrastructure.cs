#region Purpose
// One applied credit debit: the operation key that took credit from a principal, the amount, and when.
#endregion

#region Design
// Not an aggregate. The operation key is the primary key, the debit counterpart of
// CreditReceipt: a debit whose key already has a row debits nothing, so a statement the Postgres
// retry policy replays after a lost reply cannot take the credit twice. EfCreditLedger inserts it
// in the same statement as the balance update, and only when that update happened; EF never saves
// this type.
// CreditDebit: A row exists exactly when the debit has been applied.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class CreditDebit
{
  private CreditDebit()
  {
    OperationId = "";
  }

  public string OperationId { get; }

  public PrincipalId PrincipalId { get; }

  public decimal Amount { get; }

  public DateTimeOffset DebitedAt { get; }
}
