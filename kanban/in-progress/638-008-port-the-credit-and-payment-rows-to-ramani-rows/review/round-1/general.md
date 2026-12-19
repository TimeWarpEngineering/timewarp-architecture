# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 813b867319b390052f31b33d83e17710e944edf7..fde868b825a8bbd9e11cf1a5f7d79b3d6ec93a54
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/container-apps/web/platform/postgres/ledger-model.cs:6

Reconciling the Design regions dropped a fact. All four deleted *-entity-type-configuration-infrastructure.cs files said that the stores write these tables with SQL text naming the schema, tables and columns (EfCreditLedger for the credit rows, EfPaymentReferenceStore for consumed_payment_references), and that a rename which misses the SQL fails the EF payment-state tests, which run that SQL against a migrated database. The new LedgerModel defines those names as Row(Table:, Schema:) and attribute names, but neither its Design region nor any other file states this coupling. Someone renaming a table or attribute in the model has no warning that hand-written SQL must change too. Fix: add one sentence to LedgerModel's Design region, for example: 'EfCreditLedger and EfPaymentReferenceStore name these schema, table and column names in SQL text; a rename here must change that SQL, and the EF payment-state tests run it against a migrated database.'

## Reviewer notes

Reviewed commit 13bca77c9 against task.md and the implementer restatement, which matches the task word for word. The generated configurations and rows in goldens/domain-model/ledger match the deleted hand-written mappings: table names, the payments schema, keys, precision 28,10, the PrincipalId indexes on debit and receipt, the balance check constraint, Method max length 64 with Reference unbounded, and an optional nullable ConsumeId. The only additions are a typed-ID HasConversion and ValueGeneratedNever, which has-pending-model-changes reported clean. Type members: constructors stay private but now take parameters that EF binds by name; credit properties stay get-only; reference setters stay private; no row has a Version. Two public members are added, MethodMaxLength and SchemaName on each credit configuration, and work.md records both. The implementer kept Reference unbounded and capped Method at 64, against the task's wording, and recorded why under Spec corrections; the old schema and the length of replay keys support that call. Both SQL writers and their tests are unchanged from master. Create and MethodOf stay on the partial. The skill entry, the template.json no-postgres exclusion, and the move of the Admin.Roles global using into the postgres block are correct. The implementer's record covers build, the targeted tests, the pending-model check, regenerate, lint-skills, the template-smoke matrix and the audit. One open suggestion (M1): the warning that the stores' raw SQL names these tables and columns was lost when the configuration files were deleted.
