# Fix the stale Status column name in the agent link index filter

## Description

`AgentHumanLinkEntityTypeConfiguration` (`source/container-apps/web/features/agent-links/agent-human-link-entity-type-configuration-infrastructure.cs`) declares the open-link uniqueness index with a filter that still names the column `"Status"`. The column was renamed to `AgentHumanLinkStatus` (migration `20261204125937_RenameTypeStemColumns`). Migrated databases are fine because the migration rewrote the index, but a database created from the model (`EnsureCreated`, or a fresh migration generated from the current model) gets a filter on a column that does not exist. Found by the task 603 implementer (2026-12-11).

## Depends on

- 603

## Goal (implementer restatement)

The open-link unique index on `agent_links.agent_links` (AgentPrincipalId, HumanPrincipalId) is
filtered to Pending and Approved rows, but the filter text still says `"Status"`. That column is
`AgentHumanLinkStatus` since migration `20261204125937_RenameTypeStemColumns`. A database built
from the model (EnsureCreated, or a migration scaffolded from the snapshot) gets a filter on a
column that does not exist.

Acceptance:

- The EF configuration builds the filter from the property name (`nameof`), so no `"Status"`
  literal remains, and a model test fails if the filter and the mapped column name ever differ.
- The snapshot changes with the fix, so a migration drops and recreates the index with the new
  filter and the snapshot records it. (Postgres already rewrote the predicate on the rename, so
  on a migrated database the recreate changes nothing.)
- A live Postgres test builds a fresh database with EnsureCreated and with Migrate, and on each
  shows the filtered unique index exists, rejects a second Pending link for the same pair, and
  still accepts a new link after the first is Denied.
- `./bin/dev build` is clean and the new test class passes.

## Requirements

- Change the index filter to the current column name; derive it from the property's column name rather than a string literal if EF allows, or add a test that fails when the literal and the mapped column differ.
- Add a migration only if the model snapshot differs after the fix; confirm the snapshot and existing migrations agree.
- Test: build the model (or `EnsureCreated` against the test database) and assert the filtered unique index exists and rejects a second open link for the same agent and human.

## Acceptance criteria

- [x] No `"Status"` literal remains in the agent-links EF configuration.
- [x] The new test passes; `./bin/dev build` and targeted tests are green.

## Results

The AgentHumanLink open-link unique index now filters on `"AgentHumanLinkStatus"`.
`AgentHumanLinkEntityTypeConfiguration.OpenLinkIndexFilter` builds the column name with
`nameof(AgentHumanLink.AgentHumanLinkStatus)`, so no `"Status"` literal remains and a later
property rename cannot leave the filter stale. The model snapshot changed, so migration
`20261212120000_FixAgentHumanLinkOpenIndexFilter` drops and recreates
`IX_agent_links_AgentPrincipalId_HumanPrincipalId` with the new filter and moves the snapshot's
`LastMigrationId`. Postgres had already rewritten the predicate when the column was renamed, so on
a migrated database the recreate leaves the same index; Down restores that same physical index
(a Down to `"Status"` would fail while the column is still `AgentHumanLinkStatus`). The migration
is hand-authored in the shape of the recent ones: `dev db add-migration` failed in the EF
scaffolder with `Could not load file or assembly 'TimeWarp.Ramani.Classes'`, which is unrelated
to this change. The new test `agent-human-link-open-index-tests.cs` checks the filter against the
column EF maps (no connection), then on a fresh database built by `EnsureCreated` and on one built
by `MigrateAsync` shows the index is unique and filters on `AgentHumanLinkStatus`, a second Pending
link for the same agent and human fails with a unique violation on that index, and a Denied link
frees the pair. Before the fix the `EnsureCreated` case fails, because the filter named a missing
column. Branch merged with `origin/master` first (task 603 added `RevokedAt` and its migration).

Gates:

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test --no-build tests/container-apps/web/web-infrastructure-tests/agent-human-link-open-index-tests.cs`: PASS (Model 1/1, Live 2/2 on Testcontainers Postgres, no skip).
- `./bin/dev test --no-build tests/container-apps/web/web-infrastructure-tests/ef-pending-migrations-probe-tests.cs`: PASS (Probe_Given_, Store_Read_Control); it migrates to the second-to-last migration, which is now 20261211160000. Both files ran in one `dev test` call.
- Neither file is a standalone runfile (web-infrastructure-tests is a csproj suite); `dev test` runs them filtered to their classes.
- `dev deps check`: not run, no package reference changed.

### How to validate

Smoke: `./bin/dev build`, then
`./bin/dev test tests/container-apps/web/web-infrastructure-tests/agent-human-link-open-index-tests.cs`
(needs Docker or a Postgres connection string).

Expect: build is 0 warnings and 0 errors; `Agent_Human_Link_Open_Index_.Model` and
`Agent_Human_Link_Open_Index_.Live` pass with no `[SKIP]` line. `grep -n '"Status"'
source/container-apps/web/features/agent-links/*.cs` finds nothing, and
`PostgresDbContextModelSnapshot.cs` shows `.HasFilter("\"AgentHumanLinkStatus\" IN (1, 2)")`.

### Review

Round 1, effort 3, roster general (one reviewer). Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Final open count 0. Disposition: clean. No wontfix and no escalation. The goal restatement matches the original task; no misread was recorded.

Paths:

- `kanban/in-progress/606-fix-the-stale-status-column-name-in-the-agent-link-index-filter/review/review-framework.md`
- `kanban/in-progress/606-fix-the-stale-status-column-name-in-the-agent-link-index-filter/review/round-1/general.md`
- `kanban/in-progress/606-fix-the-stale-status-column-name-in-the-agent-link-index-filter/review/round-1/merged.md`
- `kanban/in-progress/606-fix-the-stale-status-column-name-in-the-agent-link-index-filter/review/disposition.md`

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 55b07ae7-25c1-4d3b-92f6-24ea7d9a2956, max-turns 500, Done — 2026-12-11T23:31:33Z
- Review oracle: grok (xAI), model grok-4.7, 2026-12-12. Round 1, effort 3, roster general. The launch prompt did not supply a vendor session id.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26772-b5c4-7833-9483-a63f637039e6, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-11T23:38:06Z

## Review

- Round 1: Done
