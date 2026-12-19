# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 813b867319b390052f31b33d83e17710e944edf7..fde868b825a8bbd9e11cf1a5f7d79b3d6ec93a54
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/ledger-model.cs:6

Reconciling the Design regions dropped a fact. All four deleted *-entity-type-configuration-infrastructure.cs files said that the stores write these tables with SQL text naming the schema, tables and columns (EfCreditLedger for the credit rows, EfPaymentReferenceStore for consumed_payment_references), and that a rename which misses the SQL fails the EF payment-state tests, which run that SQL against a migrated database. The new LedgerModel defines those names as Row(Table:, Schema:) and attribute names, but neither its Design region nor any other file states this coupling. Someone renaming a table or attribute in the model has no warning that hand-written SQL must change too. Fix: add one sentence to LedgerModel's Design region, for example: 'EfCreditLedger and EfPaymentReferenceStore name these schema, table and column names in SQL text; a rename here must change that SQL, and the EF payment-state tests run it against a migrated database.'

## Reviewer summary

I reviewed task 638-008 at fde868b82: the code commit 13bca77c9 and the kanban landing commit. One finding is open (M1, a suggestion), so I'm asking for a fix pass.

**What the change does.** One Ramani model, `LedgerModel` in `platform/postgres/ledger-model.cs`, now defines CreditBalance, CreditDebit, CreditReceipt and ConsumedPaymentReference as «Row»s. The four hand-written EF configurations are deleted and generated ones replace them. Each row type is a partial in a `-domain.cs` file. `ConsumedPaymentReference.Create` and `MethodOf` stay on the hand-written partial. A model `Definition()` test was added, the eight goldens under `goldens/domain-model/ledger/` are committed, `template.json` excludes the definition test when postgres is off, and the skill moves the four rows to the modelled list.

**What I checked.**
- **Generated mappings match the deleted ones:** table names, the `payments` schema, keys, precision 28,10, the `PrincipalId` indexes on debit and receipt, `CK_credit_balances_Balance_not_negative`, Method max length 64, an unbounded Reference, and an optional `ConsumeId`.
- **Type members:** constructors stay private but now take the stored values, credit properties stay get-only, reference setters stay private, and no row has a `Version`.
- **New members:** `MethodMaxLength` on the reference row and a `SchemaName` on each credit configuration. Both are additions and are recorded in work.md's member comparison.
- **Write paths:** `EfCreditLedger` is byte-identical to master and the EF payment tests are unedited.
- **The usings move:** the `Admin.Roles` global using moved into the postgres block, which fixes an IDE0005 seen in the no-postgres template smoke.

**The spec correction is reasonable.** The task says "Reference max length 64". The old mapping capped Method at 64 and left Reference unbounded, and an `evm:` replay key is longer than 64 characters. The implementer kept the old schema and wrote that down under Spec corrections. The restatement copies the task word for word, so there is no misread for `## Learnings`.

**Gates.** I ran no build, test or audit. The implementer's record covers build, the targeted tests (14 cases), `has-pending-model-changes` clean, `regenerate-generated`, `lint-skills`, `template-smoke --matrix` plus a SmokeNoPostgres rerun, and `ganda repo audit --fix`.

**M1 (open suggestion).** The deleted configuration files' Design regions said that `EfCreditLedger` and `EfPaymentReferenceStore` write these tables in raw SQL that names the schema, tables and columns, so a rename that misses the SQL fails the EF payment-state tests. That warning now appears nowhere, including in `ledger-model.cs`, which is where the names are defined. The fix is one sentence in `ledger-model.cs`'s Design region.

I added a review line to `## Session` in work.md and left it unstaged for the host.

## Reviewer detail

fix pass needed for open findings M1
