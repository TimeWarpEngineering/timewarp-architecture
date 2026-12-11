# Fix the stale Status column name in the agent link index filter

## Description

`AgentHumanLinkEntityTypeConfiguration` (`source/container-apps/web/features/agent-links/agent-human-link-entity-type-configuration-infrastructure.cs`) declares the open-link uniqueness index with a filter that still names the column `"Status"`. The column was renamed to `AgentHumanLinkStatus` (migration `20261204125937_RenameTypeStemColumns`). Migrated databases are fine because the migration rewrote the index, but a database created from the model (`EnsureCreated`, or a fresh migration generated from the current model) gets a filter on a column that does not exist. Found by the task 603 implementer (2026-12-11).

## Depends on

- 603

## Requirements

- Change the index filter to the current column name; derive it from the property's column name rather than a string literal if EF allows, or add a test that fails when the literal and the mapped column differ.
- Add a migration only if the model snapshot differs after the fix; confirm the snapshot and existing migrations agree.
- Test: build the model (or `EnsureCreated` against the test database) and assert the filtered unique index exists and rejects a second open link for the same agent and human.

## Acceptance criteria

- [ ] No `"Status"` literal remains in the agent-links EF configuration.
- [ ] The new test passes; `./bin/dev build` and targeted tests are green.
