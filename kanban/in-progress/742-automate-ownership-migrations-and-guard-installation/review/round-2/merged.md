# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ac33e1c07ac7f5327d04bcbaad64a879252c3397..53b04b6ddade028a26ff16778da8053f9c69333b
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/ownership-migrations-infrastructure.cs:67

Violation, resolved. Policy.Drop() returned a bare `SELECT 1;` for plain aggregations, which plpgsql rejects inside EF's idempotent DO block. GetDifferences now adds the drop operation only when Install is non-empty, and the placeholder is deleted. Deployment_Should_RoundTripSnapshotAndRepairIdempotently executes an idempotent repair of the Orders model, which has plain aggregations, on PostgreSQL. It is recorded as passing.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter-tree.cs:50

Violation, resolved. EF's idempotent script indented the multi-line recursive function bodies, so the exact prosrc comparison reported false drift. TreeGuardSql now collapses the SQL to one line. It contains no line comments, so joining the lines is safe, and the Design region records the constraint. The deployment test installs from the idempotent script and then runs the standalone VerificationSql, before and after repair.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ownership-migration-tests.cs:142

Violation, resolved. The missing coverage now exists. (1) The generated migrations and snapshot are compiled, processed by ISnapshotModelProcessor and diffed to empty, for a model with both owned-type and entity parts. (2) A populated guarded table, its key column and its owner column are renamed Up and Down, with identity, owner and guard assertions. (3) The idempotent install and repair scripts are executed, including a repeat run, followed by VerificationSql. work.md records 6 of 6 tests passing with 0 skips.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/ownership-migrations-infrastructure.cs:263

Opportunity, resolved. The recursive branch of Verify() now raises the guard drift message, with the TIMEWARP_REPAIR_OWNERSHIP=1 action, when the ownership mutex table is absent or has no row. The table read sits in the ELSIF branch, so it is not planned when the table is missing. The deployment test covers both the dropped and the truncated mutex, each followed by a repair and a clean check.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: kanban/in-progress/742-automate-ownership-migrations-and-guard-installation/work.md:48

Opportunity. The fix pass 2 record does not fully cover the fix. Trigger: commit e34223fe7 changes the tree guard generator output and adds three package references to web-infrastructure-tests.csproj, which ships in generated apps. The recorded `dev template-smoke` and domain-model-ownership-tests.cs runs predate that commit. Impact: a generated-app or generator regression would first show in CI. Fix: rerun both and record the results. Wontfix rationale: reading found no defect. The generator test's only assertion on the tree SQL text is `WITH RECURSIVE`, which still holds. The same three packages are already referenced by web-infrastructure.csproj and web-server.csproj, and their pins are outside any template condition. Recurrence is already prevented: pull request CI runs template-smoke for changes under source/ and tests/, and the fast group runs the generator tests, so check that CI is green before merge.

## Reviewer summary

All four round 1 findings are fixed, and nothing is open. I added one nit about recorded results (M5) and marked it wontfix.

I reviewed the fix pass (ac33e1c07..53b04b6dd, code commit e34223fe7) and the current migration, generator and test code around it.

- **M1, idempotent script failure:** fixed. Policies with no guard SQL no longer add a drop step, and the `SELECT 1;` placeholder is gone.
- **M2, false drift report:** fixed. The recursive guard SQL is now emitted on one line, so the indentation EF adds no longer changes the function bodies that the drift check compares.
- **M3, missing tests:** fixed. New tests compile the generated migrations and snapshot, run the idempotent install and repair scripts, and rename a populated table, key and owner column in both directions.
- **M4, mutex drift:** fixed. The check now reports a missing or empty mutex table and names the repair command.
- **M5 (nit, wontfix):** the fix pass changed the guard generator and a test project that ships in the template, but it does not record a rerun of the template smoke or the generator ownership tests. I read the affected assertions and package references and found no defect. The PR's CI runs both, so check that it is green before merging.

I ran no build, tests or audit. The recorded results show a clean build, 6 of 6 ownership migration tests passing, and an audit with 0 failures and 4 warnings. The implementer's goal restatement matches the task, so there is no misread to record. My only edit was the review disposition in the Results section of `work.md`, left unstaged.
