#region Purpose
// One principal's prepaid credit balance row in the durable credit ledger.
#endregion

#region Design
// Not an aggregate. EfCreditLedger writes it only with single SQL statements (an upsert on
// credit, a conditional update on debit), so EF never tracks or saves this type; it exists for the
// mapping and for reads. Balance is decimal major units of the account currency, the same unit
// ICreditLedger uses, and never below zero.
// CreditBalance: Created by the first credit for the principal.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class CreditBalance
{
  private CreditBalance() { }

  public PrincipalId PrincipalId { get; }

  public decimal Balance { get; }

  public DateTimeOffset UpdatedAt { get; }
}
