## Goal (implementer restatement)

Port the credit and payment rows to Ramani rows

Model `CreditBalance`, `CreditDebit`, `CreditReceipt` and `ConsumedPaymentReference` (`platform/postgres/`) as «Row»s in one model, the ledger. They stay one ledger store: `EfCreditLedger` keeps writing the credit rows with single SQL statements, and `EfPaymentReferenceStore` keeps inserting the consumed reference once. Neither write path changes.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required


- One model holder for the four rows. Keys: `PrincipalId` (balance), `OperationId` (debit), `ReceiptId` (receipt), `Reference` (consumed reference, max length 64). Amounts and the balance keep precision 28,10. Debit and receipt keep their index on `PrincipalId`. The balance keeps `CK_credit_balances_Balance_not_negative` (638-003). `ConsumeId` stays optional.
- `ConsumedPaymentReference.Create` and `MethodOf` stay on the hand-written partial.
- The generated configurations replace the four hand-written ones and keep `TableName` and the shared `SchemaName` the credit configurations read today.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).
- The SQL in `EfCreditLedger` names tables and columns; its tests pass unedited.


- Ledger model and partials
- Generated configurations, schema name kept
- Pending-model check; ledger and reference store tests
- Golden committed; Design regions reconciled

## Session

2026-12-19. Implementing 638-008 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T07:50:06Z
- Review round 1 (general axis, effort 2): reviewer claude (vendor anthropic, model claude-opus-5-5), reviewed fde868b82. One open suggestion, M1: the deleted mapping Design regions' note that the store SQL names these tables and columns was not carried to `ledger-model.cs`. Fix pass requested.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6063de99-98ff-4b96-9447-c20bdfce1edc, max-turns 120, artifacts verdict.json — 2026-12-19T07:52:42Z
- Fix pass 2 addressed M1 by documenting the SQL dependencies of both stores in LedgerModel.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-19T07:58:23Z
- Review round 2 (general axis, effort 1): reviewer claude (vendor anthropic, model claude-opus-5-5), reviewed 81c6d0a0e. M1 fixed by the added Design sentence in `ledger-model.cs`; no new findings. Disposition: clean.

## Spec corrections

- Original line reads “`Reference` (consumed reference, max length 64)”. Keep `Reference` as the unbounded text key and `Method` at max length 64, as in the original configuration. An evm: prefix, chain id and 64 hex digits already exceed 64 characters. Truncating or rejecting those replay keys would change the store contract.

## Member comparison

Compared each original type and configuration with the eight generated files and retained partials. The row types move from web-infrastructure to web-domain with the same Payment namespace. Each constructor stays private and now takes the stored attributes instead of being parameterless. The 11 credit properties remain get-only. All four reference properties keep their private setters, including nullable ConsumeId. Property types and compiler backing field names stay the same. Create and MethodOf keep their signatures and validation. None of the four rows has a Version or identity base before or after the port.

Configure signatures, TableName values and ConsumedPaymentReferenceEntityTypeConfiguration.SchemaName remain available. The generator adds MethodMaxLength and a SchemaName constant to each credit configuration with the same payments value. The mappings now declare typed ID conversion and ValueGeneratedNever for keys. The check, indexes and precision match the original mappings.

## Results

LedgerModel now defines the four payment rows and generates their EF mappings. The partials retain the payment reference factory and method parsing, and both SQL writers are unchanged. The PostgreSQL tests verified replay and concurrency behavior, and EF found no schema changes. Generated apps without PostgreSQL exclude the ledger definition test.

### How to validate

- Smoke with `./bin/dev build`. Expect a clean Release build. Passed with zero warnings and errors after removing redundant braces from three empty partials.
- Smoke with `./bin/dev test tests/container-apps/web/web-domain-tests/domain-model/ledger-model-definition-tests.cs tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs tests/container-apps/web/web-server-integration-tests/features/payment/payment-state-registration-tests.cs`. These are project tests without standalone JARIBU_MULTI guards. The CLI selected four classes in one run. Expect all 14 cases to pass without skips.
  - `ledger-model-definition-tests.cs` passed 1 case covering the four classes and runtime diagnostics.
  - `ef-payment-state-tests.cs` passed 7 ledger and 4 reference-store cases unchanged against PostgreSQL.
  - `payment-state-registration-tests.cs` passed 2 store selection cases.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` reported no changes since the last migration.
- `./bin/dev regenerate-generated` wrote eight ledger goldens. Expect no diff outside that golden folder from regeneration.
- `./bin/dev lint-skills` passed.
- `./bin/dev template-smoke --matrix` passed seven variants. SmokeNoPostgres reported IDE0005 for the Roles import in web-infrastructure. Moved the import into the postgres block and verified the Release build again.
- `./bin/dev template-smoke --variant SmokeNoPostgres` passed on rerun. Confirmed the ledger model and definition test appear in SmokeDefault and are absent in SmokeNoPostgres.
- `ganda repo audit --fix` passed 47 checks with zero failures and zero warnings.

#### M1 validation

- `./bin/dev build` passed with zero warnings and errors.
- Smoke with `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs`. Expect both stores to execute their SQL against a migrated database. All 11 cases passed with zero skips.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
