#region Purpose
// One principal's prepaid credit balance row in the durable credit ledger.
#endregion

#region Design
// LedgerModel generates this row and its mapping.
// EfCreditLedger writes it only with single SQL statements (an upsert on
// credit, a conditional update on debit), so EF never tracks or saves this type; it exists for the
// mapping and for reads. Balance is decimal major units of the account currency, the same unit
// ICreditLedger uses, and never below zero.
// The row stays one principal (task 727). An organization plan is not a column on this balance.
// CreditBalance: Created by the first credit for the principal.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed partial class CreditBalance;
