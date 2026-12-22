#region Purpose
// Define the four ledger rows and their PostgreSQL mappings.
#endregion

#region Design
// EfCreditLedger updates balances and records replay keys in single SQL statements.
// If you rename a schema, table or column here, update the SQL in EfCreditLedger
// and EfPaymentReferenceStore. The EF payment-state tests run that SQL against
// a migrated database.
// The balance check also protects against negative balances from other writers.
// Principal indexes support history queries. Receipt, operation and payment reference
// keys come from callers or payment methods and have no fixed length.
#endregion

namespace TimeWarp.Architecture.Payment;

internal static class LedgerModel
{
  public static global::TimeWarp.Ramani.Classes.ClassModelDefinition Definition() =>
    global::TimeWarp.Ramani.Classes.ClassModel.Named("ledger")
      .Records(global::TimeWarp.Ramani.Classes.RecordEmission.Off)
      .ApplyProfile<DomainModel.DomainProfile>()
      .Class("CreditBalance", static rowClassBuilder => rowClassBuilder
        .Apply(new DomainModel.DomainProfile.Row(Table: "credit_balances", Schema: "payments"))
        .Apply(new DomainModel.DomainProfile.CheckConstraint("CK_credit_balances_Balance_not_negative", "\"Balance\" >= 0"))
        .Attribute("PrincipalId", "PrincipalId", static attributeBuilder => attributeBuilder
          .Apply(new DomainModel.DomainProfile.Column(Key: true))
          .Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("Balance", "decimal", static attributeBuilder => attributeBuilder
          .Apply(new DomainModel.DomainProfile.Column(Precision: 28, Scale: 10))
          .Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("UpdatedAt", "DateTimeOffset", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly())))
      .Class("CreditDebit", static rowClassBuilder => rowClassBuilder
        .Apply(new DomainModel.DomainProfile.Row(Table: "credit_debits", Schema: "payments"))
        .Apply(new DomainModel.DomainProfile.Index("PrincipalId"))
        .Attribute("OperationId", "string", static attributeBuilder => attributeBuilder
          .Apply(new DomainModel.DomainProfile.Column(Key: true))
          .Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("PrincipalId", "PrincipalId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("Amount", "decimal", static attributeBuilder => attributeBuilder
          .Apply(new DomainModel.DomainProfile.Column(Precision: 28, Scale: 10))
          .Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("DebitedAt", "DateTimeOffset", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly())))
      .Class("CreditReceipt", static rowClassBuilder => rowClassBuilder
        .Apply(new DomainModel.DomainProfile.Row(Table: "credit_receipts", Schema: "payments"))
        .Apply(new DomainModel.DomainProfile.Index("PrincipalId"))
        .Attribute("ReceiptId", "string", static attributeBuilder => attributeBuilder
          .Apply(new DomainModel.DomainProfile.Column(Key: true))
          .Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("PrincipalId", "PrincipalId", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("Amount", "decimal", static attributeBuilder => attributeBuilder
          .Apply(new DomainModel.DomainProfile.Column(Precision: 28, Scale: 10))
          .Apply(new DomainModel.DomainProfile.ReadOnly()))
        .Attribute("CreditedAt", "DateTimeOffset", static attributeBuilder => attributeBuilder.Apply(new DomainModel.DomainProfile.ReadOnly())))
      .Class("ConsumedPaymentReference", static rowClassBuilder => rowClassBuilder
        .Apply(new DomainModel.DomainProfile.Row(Table: "consumed_payment_references", Schema: "payments"))
        .Attribute("Reference", "string", static attributeBuilder => attributeBuilder
          .Apply(new DomainModel.DomainProfile.Column(Key: true)))
        .Attribute("Method", "string", static attributeBuilder => attributeBuilder
          .Apply(new DomainModel.DomainProfile.Column(MaxLength: 64)))
        .Attribute("ConsumeId", "ConsumeId", "0..1")
        .Attribute("ConsumedAt", "DateTimeOffset"))
      .Build();
}
