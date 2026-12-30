# RFC: Model-driven ownership, orphan prevention and delete behavior

## Description

Define how Architecture generates domain operations and EF mappings from the UML domain model. Use Tenant owning Orders, Order composing Lines and Order referencing Customer as the smallest example. Give Customer its own path to the application. Keep all changes in Architecture. Document the Ramani contract and validate the design against a Financial example without editing either repository.

## Propagation

likely

## Settled decision matrix

Every persistent domain object except the logical application singleton has exactly one effective owner. Every ownership path is acyclic and reaches that singleton. No persisted state may contain an orphan. Organizational ownership preserves separate aggregate consistency boundaries. Cardinality alone conveys no ownership.

| Model | Effective ownership | Delete and unlink rules |
|---|---|---|
| ◆ Composition | Exclusive lifetime ownership | Cascade on whole deletion. Removing through the whole deletes the part. Forbid reparenting. |
| ◇ Aggregation | Organizational ownership | Steve chose A, Restrict by default. Block owner deletion until explicit child deletion or atomic reassignment. Never auto-transfer or unlink to an unowned state. |
| Plain association | None | NoAction by default. Enforce the FK. A surviving reference can block target deletion. |
| Typed ID without a line | No inferred relationship | A scalar alone supplies neither ownership nor an FK policy. Inventory separate mappings. |

## Checklist and acceptance criteria

- [x] Resolve Q1–Q7 in [the working RFC](rfc/rfc.md). Record evidence, reviewer tally, dissent and decision rationale. Keep the matrix fixed.
- [x] Specify valid and rejected models with expected diagnostics for missing or ambiguous owners, reversed roles, self-links, multi-hop cycles and unreachable roots. Cover data-dependent cycles during concurrent moves.
- [x] Show generated domain APIs, EF configuration and PostgreSQL DDL for each matrix row. Identify the source of each effective policy and reject incompatible overrides.
- [x] Define tests for tracked loaded and unloaded graphs, ExecuteDelete and direct SQL. Assert actual surviving rows, FK values and rollback on failure. Check parent deletion, child removal, reverse deletion, forbidden reparenting, atomic moves and failed moves. Distinguish physical deletion from status changes.
- [x] Compare Restrict and NoAction on ordinary PostgreSQL FKs where outcomes often coincide. Inspect emitted constraints as well as results. Exercise optional tracked FKs that EF may null before deletion and verify ownership cannot be lost.
- [x] Plan migration checks for existing orphans, cycles and conflicting mappings, safe backfill and rollback. Validate the example against Financial and show Explorer ancestry, effective policy and origin.
- [x] Fold accepted changes into authoritative code, tests and guidance on this task. For each explicit deferral record scope, reason and revisit condition here. Record verification in work.md.

## Session

- Created: 01a2c6a5-a76f-7fb2-8701-8b7ca7722aa9 (2026-12-30)
