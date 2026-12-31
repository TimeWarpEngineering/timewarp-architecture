# Support composition of owned entities with identity and version tracking

## Description

Complete the entity-composition deferral in [RFC 724](../../done/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/rfc/rfc.md#resolution) (PR #935, v2.0.0-beta.53). In a strict class model, let an Order aggregate compose zero or more OrderLine entities. Each line has stable typed identity and belongs to exactly one Order for its lifetime. Order remains the consistency boundary.

## Propagation

likely

## Evidence

- `source/analyzers/timewarp-architecture-analyzers/generators/ownership-graph.cs:115–119` rejects an Entity part with TWE022. The value-object path uses OwnsMany.
- `source/foundation/foundation-infrastructure/persistence/aggregate-db-context.cs:160–186` tries EF ownership then other foreign keys. The first resolvable principal may be unrelated. Resolve the composition FK explicitly for a non-EF-owned entity.
- `skills/tw-aggregate-pattern/references/ownership-and-deletion.md:32–41` describes the PostgreSQL guard and migration gap. EF schema scaffolding alone omits the trigger.

## Checklist and acceptance criteria

- [x] Generate and compile a strict Order / OrderLine fixture. Preserve OrderLineId across edits, reorder and reload. Reject duplicate identity. Emit the composition in the ownership document and EF configuration with a required owner FK and ON DELETE CASCADE.
- [x] Expose creation, edits and removal through Order. Removing a line deletes its row and preserves Order and siblings. Reject unowned creation, unlink to null and reparenting. Retain actionable diagnostics for missing or conflicting owners, invalid identity, optional ownership, cycles, aggregate-root or row parts and incompatible delete tags.
- [x] Resolve the live root for added, modified and deleted lines. Run root invariants and advance its concurrency version exactly once per successful changed save, including multiple line changes. Prove an unrelated tracked principal is untouched. Fail safely when the owner cannot be resolved. Two contexts editing the same aggregate must reject a stale save and roll back its line changes.
- [x] Exercise generated mappings against PostgreSQL. Check tracked parent deletion with loaded and unloaded lines, ExecuteDelete and direct SQL DELETE. Verify cascade and unrelated rows in a fresh context. Direct child deletion must never cascade upward. Document which operations bypass EF version checks.
- [x] Extend generated owner guards to entity parts. Prove an attempted owner change through EF and direct SQL fails and leaves the original owner intact. Verify a missing owner and a nonexistent owner are rejected. Test guard installation after table creation and before writes.
- [x] Document migration Up and Down, guard installation and rollback, identity preservation and locked backfill with validation before enforcing required FKs on populated tables. Update the aggregate skill and generator tests. Verify existing value-object guards, legacy non-strict mappings, aggregation and plain associations remain compatible. Record targeted tests, clean dev build, template smoke and skill lint.

## Notes

724 is complete. Tasks 729 (multi-tenancy) and 731 (blob storage) use the same ownership conventions independently. No external repository change is required for this scope. Exclude recursive ownership, a live-schema migration command and changes to other repositories.

## Session

- Created: 01a2c6a5-a76f-7fb2-8701-8b7ca7722aa9 (2026-12-31)
