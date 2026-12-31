## Goal (implementer restatement)

Close the migration automation deferral in RFC 724 (kanban/done/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/rfc/rfc.md:460). Generate reproducible PostgreSQL migrations from strict ownership metadata so applications need no manual SQL insertion for value-object composition, owned entities (735) or recursive aggregation (741). Preserve the existing ownership and delete rules.
- Integrate with the existing migration workflow. Derive deterministic, schema-qualified Up and Down operations from versioned ownership metadata. Preserve historical migrations when the current model changes or disappears. A second scaffold without changes emits no guard churn.
- Create functions and triggers after dependencies exist and before writes resume. Handle guard-only changes, renamed or moved tables, changed columns and removed ownership. Drop triggers before functions and dependent objects before tables. Restore prior definitions on rollback. Leave unrelated objects and legacy non-strict models untouched.
- Compare expected policy with PostgreSQL catalog state. Detect missing, disabled, misbound or outdated triggers and functions even when names match. Report schema, table, affected guard and corrective action. Verify an upgrade repairs drift and a clean check passes.
- For populated tables, preserve identities and old mappings. Require explicit authoritative input for missing ownership. Reject ambiguous mappings, null or dangling owners, multiple owners, self-links, cycles and paths without a root. Give actionable diagnostics without guessing owners or discarding rows.
- Lock all affected tables against writers in a consistent order within one transaction. Recheck data under lock, backfill, enforce constraints and guards, then verify row counts, paths and guard state before commit. Abort atomically on failure. Protect Down equivalently and refuse lossy rollback if the old schema cannot represent current data.
- Run generated migrations on disposable fresh and populated PostgreSQL schemas, including non-default schemas. Test upgrade, drift, removal, Down and replay, bad input, mid-migration failure and a competing connection attempting writes. Assert preserved rows and prior guards after failure. Prove direct SQL reparenting of composed parts and recursive cycles fail while valid organizational moves succeed.
- Update the ownership guidance for scaffolding, input, verification and rollback. Distinguish non-migration provisioning. Record generator and PostgreSQL test results, clean build, template smoke and skill lint.
724, 735 and 741 are merged. No cross-repository prerequisite. Keep existing applications opt-in. Use isolated test databases only and exclude production rollout and package release.

## Session

2026-12-31 — Implementing task 742 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-31T11:42:53Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 30298f29-b4a0-4c5f-b276-d7f176f906ec, max-turns 120, artifacts verdict.json — 2026-12-31T11:46:56Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-31T11:56:09Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

- Fix pass 2 retains the goal and all acceptance items above. Address M1–M4 with executed idempotent scripts, a compiled snapshot, populated renames and mutex drift checks.

- The design-time factory decorates Npgsql's differ. The existing add-migration and init commands both use this factory. A strict dependent's v1 annotation carries the owner column and installation SQL through EF's model snapshot. The generated Up and Down contain ordinary EF operations and frozen SQL. Non-strict models have no policy.
- PostgreSQL input uses transaction-local timewarp.ownership JSON keyed by the original primary key. Supply it on the migration connection for populated tables with missing links. A rollback that would drop rows, populated owner columns or nested links refuses to proceed. Review generated EF renames and retain all identity columns.
- Tests use the design-time differ and Npgsql migration SQL generator directly against disposable databases. The schema round trip exposed Npgsql treating a null destination schema as no move. Transfers back to public now name it explicitly.
- The active Node installation lacked Vally. The existing Node 26.15.0 installation supplied the pinned Vally 0.19.0.

## Results

Strict ownership models now scaffold PostgreSQL guard installation and rollback through EF. Migrations lock affected tables, validate authoritative backfill input, preserve existing identities and links, and check the resulting paths and catalog definitions before commit. The ownership guide covers migration input, drift repair, rollback and provisioning outside migrations. Plain aggregations skip empty drop operations. Recursive guard definitions stay stable in EF idempotent scripts, and verification reports a missing or empty mutex table with repair instructions.

### How to validate

- Smoke — Run `dev db add-migration AddOwnership` on a strict model and apply the migration to a disposable database. Scaffold again without model changes. Disable a trigger, run the guide's verification query, scaffold with `TIMEWARP_REPAIR_OWNERSHIP=1`, apply and verify again.
- Expect — The second scaffold emits no guard operations. Verification names the disabled guard and passes after repair. Invalid links and lossy rollback fail atomically. Composition rejects SQL reparenting. Recursive moves accept rooted paths and reject cycles.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ownership-migration-tests.cs tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-ownership-tests.cs` passed in one invocation. Both files are project-based Jaribu suites.
- `ownership-migration-tests.cs` passed all 4 PostgreSQL tests with no skips, including fresh creation, populated backfill, drift and repair, schema move, removal, Down, replay, competing writes and failure recovery.
- `domain-model-ownership-tests.cs` passed all 24 generator tests with no skips.
- `PATH="$HOME/.local/share/mise/installs/node/26.15.0/bin:$PATH" ./bin/dev lint-skills` passed all 17 skills and both eval specs.
- `./bin/dev template-smoke` passed SmokeDefault and SmokeNoPostgres, including the generated CLI checks and standalone tests.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings (build-settings, gitignore-scope, workflow-settings, written-paths).

#### Fix pass 2

- Smoke — Compile the mixed Orders and Folders C# migrations and snapshot in memory. Apply EF's idempotent install and repair scripts to isolated PostgreSQL, repeat the upgrade, and run standalone verification. Drop and truncate the mutex separately. Rename a populated composition table, its key and its owner column, then reverse the migration.
- Expect — The processed snapshot produces an empty diff. Standalone verification passes after install and repair, and identifies both mutex failures. Up and Down preserve the original identity and owner. The renamed guard rejects reparenting.
- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ownership-migration-tests.cs` rebuilt the project-based Jaribu suite after the design-time service lookup fix. All 6 tests passed with 0 skips, including the compiled snapshot, idempotent deployment, both mutex failures and populated renames.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings (build-settings, gitignore-scope, workflow-settings, written-paths).

### Review disposition

- Rounds: 2, effort 2, roster general.
- Final counts: 0 open, 4 fixed (M1, M2, M3 bugs; M4 suggestion), 1 wontfix (M5 nit).
- Disposition: accepted-exceptions. M5: fix pass 2 changed the tree guard generator and a template test project, but records no rerun of `dev template-smoke` or `domain-model-ownership-tests.cs`. The reviewer read the affected assertions and package references and found no defect. The pull request's CI covers both, so check that it is green before merge.
- Paths: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md` (host-rendered).
