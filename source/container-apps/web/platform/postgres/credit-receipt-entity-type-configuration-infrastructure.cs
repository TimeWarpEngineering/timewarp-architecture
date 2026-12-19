#region Purpose
// EF Core mapping for applied credit receipts: schema payments, table credit_receipts, keyed by receipt id.
#endregion

#region Design
// This ledger row is not modelled yet. No aggregate currently owns it.
// Its placement is a modelled «Row» of its own, not part of an aggregate; task 638-008 ports it.
// The receipt id is the primary key (unbounded text: the facilitator decides its shape), so its
// unique index is the idempotency check. Indexed by
// principal for an operator's per-principal history. EfCreditLedger names this table and its
// columns in SQL text; the EF ledger tests run that SQL against a migrated database.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class CreditReceiptEntityTypeConfiguration : IEntityTypeConfiguration<CreditReceipt>
{
  public const string TableName = "credit_receipts";

  public void Configure(EntityTypeBuilder<CreditReceipt> builder)
  {
    builder.ToTable(TableName, ConsumedPaymentReferenceEntityTypeConfiguration.SchemaName);
    builder.HasKey(creditReceipt => creditReceipt.ReceiptId);
    builder.Property(creditReceipt => creditReceipt.ReceiptId).IsRequired();
    builder.Property(creditReceipt => creditReceipt.PrincipalId).IsRequired();
    builder.Property(creditReceipt => creditReceipt.Amount).HasPrecision(28, 10).IsRequired();
    builder.Property(creditReceipt => creditReceipt.CreditedAt).IsRequired();
    builder.HasIndex(creditReceipt => creditReceipt.PrincipalId);
  }
}
