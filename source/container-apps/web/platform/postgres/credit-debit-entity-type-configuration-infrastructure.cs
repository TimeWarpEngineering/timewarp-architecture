#region Purpose
// EF Core mapping for applied credit debits: schema payments, table credit_debits, keyed by operation id.
#endregion

#region Design
// This ledger row is not modelled yet. No aggregate currently owns it.
// Its placement is a modelled «Row» of its own, not part of an aggregate; task 638-008 ports it.
// The operation id is the primary key (unbounded text: the caller decides its shape), so its
// unique index is the replay check, as the receipt id is for credits. Indexed by principal for an
// operator's per-principal history. EfCreditLedger names this table and its columns in SQL text;
// the EF ledger tests run that SQL against a migrated database.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class CreditDebitEntityTypeConfiguration : IEntityTypeConfiguration<CreditDebit>
{
  public const string TableName = "credit_debits";

  public void Configure(EntityTypeBuilder<CreditDebit> builder)
  {
    builder.ToTable(TableName, ConsumedPaymentReferenceEntityTypeConfiguration.SchemaName);
    builder.HasKey(creditDebit => creditDebit.OperationId);
    builder.Property(creditDebit => creditDebit.OperationId).IsRequired();
    builder.Property(creditDebit => creditDebit.PrincipalId).IsRequired();
    builder.Property(creditDebit => creditDebit.Amount).HasPrecision(28, 10).IsRequired();
    builder.Property(creditDebit => creditDebit.DebitedAt).IsRequired();
    builder.HasIndex(creditDebit => creditDebit.PrincipalId);
  }
}
