# Automate ownership migrations and guard installation

## Description

Close the migration automation deferral in RFC 724 (kanban/done/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/rfc/rfc.md:460). Generate reproducible PostgreSQL migrations from strict ownership metadata so applications need no manual SQL insertion for value-object composition, owned entities (735) or recursive aggregation (741). Preserve the existing ownership and delete rules.

## Propagation

likely

## Evidence

- `tools/dev-cli/endpoints/db-add-migration-command.cs:2–14` scaffolds EF migrations. `source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:114–160` emits separate guard SQL, including recursive guards.
- `skills/tw-aggregate-pattern/references/ownership-and-deletion.md:45–62,71–77,103–114` requires manual installation after table creation and before writes, locked backfill and ordered rollback. EF scaffolding alone omits the triggers.

## Checklist and acceptance criteria

- [x] Integrate with the existing migration workflow. Derive deterministic, schema-qualified Up and Down operations from versioned ownership metadata. Preserve historical migrations when the current model changes or disappears. A second scaffold without changes emits no guard churn.
- [x] Create functions and triggers after dependencies exist and before writes resume. Handle guard-only changes, renamed or moved tables, changed columns and removed ownership. Drop triggers before functions and dependent objects before tables. Restore prior definitions on rollback. Leave unrelated objects and legacy non-strict models untouched.
- [x] Compare expected policy with PostgreSQL catalog state. Detect missing, disabled, misbound or outdated triggers and functions even when names match. Report schema, table, affected guard and corrective action. Verify an upgrade repairs drift and a clean check passes.
- [x] For populated tables, preserve identities and old mappings. Require explicit authoritative input for missing ownership. Reject ambiguous mappings, null or dangling owners, multiple owners, self-links, cycles and paths without a root. Give actionable diagnostics without guessing owners or discarding rows.
- [x] Lock all affected tables against writers in a consistent order within one transaction. Recheck data under lock, backfill, enforce constraints and guards, then verify row counts, paths and guard state before commit. Abort atomically on failure. Protect Down equivalently and refuse lossy rollback if the old schema cannot represent current data.
- [x] Run generated migrations on disposable fresh and populated PostgreSQL schemas, including non-default schemas. Test upgrade, drift, removal, Down and replay, bad input, mid-migration failure and a competing connection attempting writes. Assert preserved rows and prior guards after failure. Prove direct SQL reparenting of composed parts and recursive cycles fail while valid organizational moves succeed.
- [x] Update the ownership guidance for scaffolding, input, verification and rollback. Distinguish non-migration provisioning. Record generator and PostgreSQL test results, clean build, template smoke and skill lint.

## Notes

724, 735 and 741 are merged. No cross-repository prerequisite. Keep existing applications opt-in. Use isolated test databases only and exclude production rollout and package release.

## Session

- Created: 1474909 (2026-12-31)
