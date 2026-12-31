# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ac33e1c07ac7f5327d04bcbaad64a879252c3397..53b04b6ddade028a26ff16778da8053f9c69333b
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/platform/postgres/ownership-migrations-infrastructure.cs:67

Violation, resolved. Policy.Drop() returned a bare `SELECT 1;` for plain aggregations, which plpgsql rejects inside EF's idempotent DO block. GetDifferences now adds the drop operation only when Install is non-empty, and the placeholder is deleted. Deployment_Should_RoundTripSnapshotAndRepairIdempotently executes an idempotent repair of the Orders model, which has plain aggregations, on PostgreSQL. It is recorded as passing.

### M2 — Severity: bug — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter-tree.cs:50

Violation, resolved. EF's idempotent script indented the multi-line recursive function bodies, so the exact prosrc comparison reported false drift. TreeGuardSql now collapses the SQL to one line. It contains no line comments, so joining the lines is safe, and the Design region records the constraint. The deployment test installs from the idempotent script and then runs the standalone VerificationSql, before and after repair.

### M3 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/ownership-migration-tests.cs:142

Violation, resolved. The missing coverage now exists. (1) The generated migrations and snapshot are compiled, processed by ISnapshotModelProcessor and diffed to empty, for a model with both owned-type and entity parts. (2) A populated guarded table, its key column and its owner column are renamed Up and Down, with identity, owner and guard assertions. (3) The idempotent install and repair scripts are executed, including a repeat run, followed by VerificationSql. work.md records 6 of 6 tests passing with 0 skips.

### M4 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/postgres/ownership-migrations-infrastructure.cs:263

Opportunity, resolved. The recursive branch of Verify() now raises the guard drift message, with the TIMEWARP_REPAIR_OWNERSHIP=1 action, when the ownership mutex table is absent or has no row. The table read sits in the ELSIF branch, so it is not planned when the table is missing. The deployment test covers both the dropped and the truncated mutex, each followed by a repair and a clean check.

### M5 — Severity: nit — Status: wontfix

- Location: kanban/in-progress/742-automate-ownership-migrations-and-guard-installation/work.md:48

Opportunity. The fix pass 2 record does not fully cover the fix. Trigger: commit e34223fe7 changes the tree guard generator output and adds three package references to web-infrastructure-tests.csproj, which ships in generated apps. The recorded `dev template-smoke` and domain-model-ownership-tests.cs runs predate that commit. Impact: a generated-app or generator regression would first show in CI. Fix: rerun both and record the results. Wontfix rationale: reading found no defect. The generator test's only assertion on the tree SQL text is `WITH RECURSIVE`, which still holds. The same three packages are already referenced by web-infrastructure.csproj and web-server.csproj, and their pins are outside any template condition. Recurrence is already prevented: pull request CI runs template-smoke for changes under source/ and tests/, and the fast group runs the generator tests, so check that CI is green before merge.

## Reviewer notes

Reviewed the delta since round 1 (code commit e34223fe7 and the kitchen updates) against M1 to M4, the goal restatement and the original task. Read the current ownership differ, the tree and composition guard emitters, the migration tests, the generator ownership tests, the ownership guide, the package pins, the template exclusions and the CI workflow's template-smoke conditions. Concluded that M1 to M4 are fixed at their cause and covered by tests recorded as passing against PostgreSQL. Found no new code defect in the fix. Recorded one nit, M5: the template smoke and generator tests were not rerun after the fix. It is wontfix because the pull request's CI runs both. The restatement matches the task, so there is no misread. No targeted command was needed, and no build, test or audit was run.
