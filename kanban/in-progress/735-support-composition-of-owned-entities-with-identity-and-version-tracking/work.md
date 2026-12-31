## Goal (implementer restatement)

Complete the entity-composition deferral in [RFC 724](../../done/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/rfc/rfc.md#resolution) (PR #935, v2.0.0-beta.53). In a strict class model, let an Order aggregate compose zero or more OrderLine entities. Each line has stable typed identity and belongs to exactly one Order for its lifetime. Order remains the consistency boundary.
- Generate and compile a strict Order / OrderLine fixture. Preserve OrderLineId across edits, reorder and reload. Reject duplicate identity. Emit the composition in the ownership document and EF configuration with a required owner FK and ON DELETE CASCADE.
- Expose creation, edits and removal through Order. Removing a line deletes its row and preserves Order and siblings. Reject unowned creation, unlink to null and reparenting. Retain actionable diagnostics for missing or conflicting owners, invalid identity, optional ownership, cycles, aggregate-root or row parts and incompatible delete tags.
- Resolve the live root for added, modified and deleted lines. Run root invariants and advance its concurrency version exactly once per successful changed save, including multiple line changes. Prove an unrelated tracked principal is untouched. Fail safely when the owner cannot be resolved. Two contexts editing the same aggregate must reject a stale save and roll back its line changes.
- Exercise generated mappings against PostgreSQL. Check tracked parent deletion with loaded and unloaded lines, ExecuteDelete and direct SQL DELETE. Verify cascade and unrelated rows in a fresh context. Direct child deletion must never cascade upward. Document which operations bypass EF version checks.
- Extend generated owner guards to entity parts. Prove an attempted owner change through EF and direct SQL fails and leaves the original owner intact. Verify a missing owner and a nonexistent owner are rejected. Test guard installation after table creation and before writes.
- Document migration Up and Down, guard installation and rollback, identity preservation and locked backfill with validation before enforcing required FKs on populated tables. Update the aggregate skill and generator tests. Verify existing value-object guards, legacy non-strict mappings, aggregation and plain associations remain compatible. Record targeted tests, clean dev build, template smoke and skill lint.

724 is complete. Tasks 729 (multi-tenancy) and 731 (blob storage) use the same ownership conventions independently. No external repository change is required for this scope. Exclude recursive ownership, a live-schema migration command and changes to other repositories.

## Session

- Created: 01a2c6a5-a76f-7fb2-8701-8b7ca7722aa9 (2026-12-31)
- Implementation in the existing task 735 claim. Extended the existing Orders teaching library so value objects and identified entities exercise the same generated guards. The Customer association on OrderLine deliberately gives the tracker a second principal.
- EF loads the backing collection through field access. Order exposes read-only lines and orders them by a stored position for display. No live schema migration or recursive composition is included.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-31T04:40:12Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 43f103c2-cf08-40b3-92bb-b2dd964a5f8f, max-turns 120, artifacts verdict.json — 2026-12-31T04:43:12Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-31T04:55:51Z

## Results

Strict aggregate models can now compose entities with a stable typed key and a required cascading owner FK. The generated mapping marks that FK so AggregateDbContext validates and versions the owning root once even when a line references another tracked aggregate. PostgreSQL coverage verifies immutable ownership, rollback of stale saves and downward deletion. EF mappings and owner guards share the root schema for composed entities and their nested value objects. TWE022 rejects Table or Schema on a composed entity and identifies where to set them. The aggregate skill documents guard installation and migration of populated tables.

### How to validate

- Smoke with `./bin/dev build`. Passed with zero warnings and zero errors after correcting identifier names and splitting the PostgreSQL suite.
- Run the following files together with `./bin/dev test`. These are registered project suites, without standalone JARIBU_MULTI guards. The generator fixture and teaching library compile through these suites.
- `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-ownership-tests.cs` passed 19 tests after correcting two assertions and rerunning this file with `./bin/dev test`.
- `tests/container-apps/web/web-infrastructure-tests/entity-composition-tests.cs` passed 4 PostgreSQL tests.
- `tests/container-apps/web/web-infrastructure-tests/ownership-delete-behavior-tests.cs` passed 13 PostgreSQL tests.
- `tests/foundation/foundation-infrastructure-tests/aggregate-db-context-tests.cs` passed 10 tests across two classes.
- Expect the edited line to retain its id, the order version to advance once per save, the customer to remain unchanged, and a stale write to leave only the winning edits. An attempted owner change fails in EF and in PostgreSQL. Deleting an order removes only its own parts.
- `./bin/dev template-smoke` passed SmokeDefault and SmokeNoPostgres, including generated CLI and test checks.
- `./bin/dev lint-skills` passed 17 skills and both evals with the pinned Vally 0.19.0 installed under /tmp because the existing shim reported no version.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings (build-settings, gitignore-scope, workflow-settings, written-paths).
- `./bin/dev check-version` passed for 2.0.0-beta.54.

#### Round 1 fixes for M1 and M2

- Smoke with `./bin/dev build`. Passed with zero warnings and errors after fixing TWA0023 and IDE1006 naming violations.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-ownership-tests.cs` passed all 22 tests in the registered suite.
- Expect both the order_lines and Note mappings, trigger targets and functions to use sales. Setting either Table or Schema directly on the composed entity produces TWE022 and no generated sources.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings (build-settings, gitignore-scope, workflow-settings, written-paths).

### Review

- Round 1, effort 2, roster `general`, reviewed 4f3e88dad. One bug (M1) and one suggestion (M2) are open, so disposition waits for the fix pass. Findings are in `review/round-1/`.
- The implementer restatement matches the task. No misread.
- Round 2, effort 2, roster `general`, reviewed the fix delta at 369e2f6bd. M1 and M2 are fixed and there are no new findings.
- Final counts: 1 bug fixed, 1 suggestion fixed, 0 open, 0 wontfix. Disposition: `clean`. Findings are in `review/round-1/` and `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
