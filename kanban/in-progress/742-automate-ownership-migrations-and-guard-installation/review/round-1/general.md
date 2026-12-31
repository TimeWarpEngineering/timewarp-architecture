# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 352203b8ca41b7b5f1a1a682c2c79760313823cc..ac33e1c07ac7f5327d04bcbaad64a879252c3397
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/platform/postgres/ownership-migrations-infrastructure.cs:230

Violation. Policy.Drop() returns `SELECT 1;` when a policy has no guard SQL, which is every plain (non-recursive) aggregation in a strict model. EF's idempotent script wraps each operation in `DO $EF$ BEGIN IF NOT EXISTS(...) THEN ... END IF; END $EF$`, and plpgsql rejects a bare SELECT there with 'query has no destination for result data' (42601). Trigger (produced path): the AppHost publishes an idempotent script (postgres-resources.cs:247 PublishAsMigrationScript) and `dev deploy migrate` pipes it into psql for compose and kubernetes. Any migration that removes or replaces such a policy fails: a TIMEWARP_REPAIR_OWNERSHIP scaffold of a model like the teaching Orders model, a schema move, a plain-to-recursive change, or a removal. Checked with one targeted command, a scratch `dotnet run probe.cs` calling IMigrator.GenerateScript(Idempotent) on EF 11.0.1 / Npgsql 11.0.0. It printed the bare `SELECT 1;` inside the DO block; the script was not executed on PostgreSQL. Impact: the deployment migration aborts. Fix: add no drop operation when Install is empty, and delete the placeholder. Recurrence: a test that executes the idempotent script (see M3).

### M2 — Severity: bug — Status: open

- Location: source/container-apps/web/platform/postgres/ownership-migrations-infrastructure.cs:282

Violation. Check() compares pg_proc.prosrc to the frozen function body byte for byte, but EF's idempotent script indents every line of a migration command, including lines inside `$fn$` bodies. The same scratch probe as M1 showed a multi-line function body gaining four spaces per line. The recursive guard functions in TreeGuardSql are multi-line, so a database migrated with `dev deploy migrate` (compose or kubernetes) stores an indented body. The verify step inside the script passes because its literal is indented the same way. The guide's `OwnershipMigrations.VerificationSql(model)` check then compares the unindented text and reports 'guard drift' on a healthy database, and a repair applied through the same script does not clear it. Impact: breaks the acceptance item that a clean check passes and an upgrade repairs drift. Composition guards are single-line and unaffected. Fix: make the comparison or the emitted body independent of indentation, for example emit the recursive function bodies on one line as CompositionSql does, or normalize whitespace on both sides. Recurrence: a test that installs from the idempotent script and then runs VerificationSql.

### M3 — Severity: bug — Status: open

- Location: tests/container-apps/web/web-infrastructure-tests/ownership-migration-tests.cs:163

Violation: required coverage is missing for behavior the checklist marks done. (1) The 'second scaffold emits no guard churn' test passes the same IRelationalModel instance as source and target (line 20). The annotation therefore never goes through the generated C# model snapshot, for either the owned-type or the entity form. The Smoke steps describe running `dev db add-migration` twice, but Results does not record that anyone ran them, and Notes says the tests call the differ directly. (2) No test renames a guarded table, its owner column or a key column. The checklist claims renamed tables and changed columns, and StageBackfill and GetDifferences have dedicated rename branches; only a schema move is run. (3) No test generates or executes the idempotent script the repo deploys with, which is why M1 and M2 were not caught. Fix: add a snapshot round-trip test (scaffold with IMigrationsScaffolder or compile the generated snapshot, then diff to empty), a populated rename test for table and owner column with Up and Down, and an idempotent-script run covering recursive guards and a repair of a model with a plain aggregation, followed by VerificationSql. Record the results in work.md.

### M4 — Severity: suggestion — Status: open

- Location: source/container-apps/web/platform/postgres/ownership-migrations-infrastructure.cs:244

Opportunity. For recursive ownership, Verify() checks both triggers and functions but not the `{Table}_ownership_mutex` table or its single row, which the serialize function depends on. Trigger: the mutex table is dropped or emptied, for example by a cleanup that truncates every table. Impact: verification passes while every write to the hierarchy fails, with a missing relation or 'ownership mutex missing'. It fails closed, so no data is corrupted, but the drift check reports a broken guard as clean and gives no corrective action. Fix: in the recursive branch, raise the same 'guard drift, scaffold with TIMEWARP_REPAIR_OWNERSHIP=1' message when the mutex table is absent or has no row. The existing repair already recreates both. Recurrence: add mutex drop and truncate cases to a recursive drift test; the current drift loop covers composition guards only.

## Reviewer notes

Reviewed the full diff against the original task and the implementer's restatement, which match. Read the guard emitter and its policy annotations, the OwnershipMigrations differ decorator, the design-time factory wiring, the four PostgreSQL migration tests, the ownership guide, the add-migration command, and the published-script deployment path.

Sound on reading: policies come from the snapshot and target models, so old migrations keep frozen SQL. Locks are sorted and placed first. Triggers drop before functions and tables. Missing owners need exactly one input record per old primary key. Existing identities and links are compared through a temporary snapshot table. Rooted paths and catalog state are checked before commit. Rollback refuses to drop populated guarded tables, owner columns or nested links. Non-strict models get no annotation. The new test file sits under a folder the template already excludes when postgres is off.

Not sound: the generated SQL was not designed for EF's idempotent script, which is how compose and kubernetes deployments apply migrations. A bare SELECT placeholder fails inside its plpgsql wrapper (M1), and its indentation changes the stored recursive function bodies so the exact-text drift check gives a false failure (M2). Snapshot round trip, renames and the idempotent script have no recorded coverage (M3). The recursive drift check ignores the mutex table (M4).

The build, 4 migration tests, 24 generator tests, skill lint, template smoke and audit are recorded as passing and were not re-run. One targeted scratch command was used for M1 and M2.
