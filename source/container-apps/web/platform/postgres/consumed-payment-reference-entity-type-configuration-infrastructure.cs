#region Purpose
// EF Core mapping for spent MPP references: schema payments, table consumed_payment_references, keyed by the reference.
#endregion

#region Design
// This ledger row is not modelled yet. No aggregate currently owns it.
// Its placement is a modelled «Row» of its own, not part of an aggregate; task 638-008 ports it.
// The reference is the primary key and unbounded text (a method decides its key's shape), so Postgres's unique index on it is what makes consume-once
// atomic across replicas (EfPaymentReferenceStore inserts with ON CONFLICT DO NOTHING). The
// store writes this table with SQL text that names the schema, table, and columns; those names
// are the constants here and the column names are the property names. The EF store tests run
// that SQL against a migrated database, so a rename that misses the SQL fails them.
// ConsumeId is a nullable uuid (task 611): rows spent before the column existed keep null, which
// matches no call. Discovered by ApplyConfigurationsFromAssembly. This file lives under platform/postgres so a
// generated app with the flag off does not compile it.
#endregion

namespace TimeWarp.Architecture.Payment;

public sealed class ConsumedPaymentReferenceEntityTypeConfiguration : IEntityTypeConfiguration<ConsumedPaymentReference>
{
  public const string SchemaName = "payments";

  public const string TableName = "consumed_payment_references";

  public void Configure(EntityTypeBuilder<ConsumedPaymentReference> builder)
  {
    builder.ToTable(TableName, SchemaName);
    builder.HasKey(consumedPaymentReference => consumedPaymentReference.Reference);
    builder.Property(consumedPaymentReference => consumedPaymentReference.Reference).IsRequired();
    builder.Property(consumedPaymentReference => consumedPaymentReference.Method).HasMaxLength(64).IsRequired();
    builder.Property(consumedPaymentReference => consumedPaymentReference.ConsumeId);
    builder.Property(consumedPaymentReference => consumedPaymentReference.ConsumedAt).IsRequired();
  }
}
