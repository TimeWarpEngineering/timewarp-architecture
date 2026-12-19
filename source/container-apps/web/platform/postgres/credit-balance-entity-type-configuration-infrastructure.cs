#region Purpose
// EF Core mapping for credit balances: schema payments, table credit_balances, one row per principal.
#endregion

#region Design
// This ledger row is not modelled yet. No aggregate currently owns it.
// Its placement is a modelled «Row» of its own, not part of an aggregate; task 638-008 ports it.
// PrincipalId is the primary key (uuid through the TypedId convention). Balance is numeric(28,10)
// with a check constraint that it is not negative, a second belt under EfCreditLedger's
// conditional debit. EfCreditLedger names this table and its columns in SQL text; the EF ledger
// tests run that SQL against a migrated database.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class CreditBalanceEntityTypeConfiguration : IEntityTypeConfiguration<CreditBalance>
{
  public const string TableName = "credit_balances";

  public void Configure(EntityTypeBuilder<CreditBalance> builder)
  {
    builder.ToTable(TableName, ConsumedPaymentReferenceEntityTypeConfiguration.SchemaName, static tableBuilder =>
      tableBuilder.HasCheckConstraint("CK_credit_balances_Balance_not_negative", "\"Balance\" >= 0"));
    builder.HasKey(creditBalance => creditBalance.PrincipalId);
    builder.Property(creditBalance => creditBalance.PrincipalId).IsRequired();
    builder.Property(creditBalance => creditBalance.Balance).HasPrecision(28, 10).IsRequired();
    builder.Property(creditBalance => creditBalance.UpdatedAt).IsRequired();
  }
}
