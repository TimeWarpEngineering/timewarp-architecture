# Port the credit and payment rows to Ramani rows

## Parent

638

## Depends on

- 638-001
- 638-003

## Description

Model `CreditBalance`, `CreditDebit`, `CreditReceipt` and `ConsumedPaymentReference`
(`platform/postgres/`) as «Row»s in one model, the ledger. They stay one ledger store:
`EfCreditLedger` keeps writing the credit rows with single SQL statements, and
`EfPaymentReferenceStore` keeps inserting the consumed reference once. Neither write path changes.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- One model holder for the four rows. Keys: `PrincipalId` (balance), `OperationId` (debit),
  `ReceiptId` (receipt), `Reference` (consumed reference, max length 64). Amounts and the balance
  keep precision 28,10. Debit and receipt keep their index on `PrincipalId`. The balance keeps
  `CK_credit_balances_Balance_not_negative` (638-003). `ConsumeId` stays optional.
- `ConsumedPaymentReference.Create` and `MethodOf` stay on the hand-written partial.
- The generated configurations replace the four hand-written ones and keep `TableName` and the
  shared `SchemaName` the credit configurations read today.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).
- The SQL in `EfCreditLedger` names tables and columns; its tests pass unedited.

## Checklist

- [ ] Ledger model and partials
- [ ] Generated configurations, schema name kept
- [ ] Pending-model check; ledger and reference store tests
- [ ] Golden committed; Design regions reconciled

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. Depends on 638-001 («Row») and 638-003 (check constraint).
