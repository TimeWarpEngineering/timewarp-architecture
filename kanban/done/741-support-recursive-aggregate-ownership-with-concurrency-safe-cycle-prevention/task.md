# Support recursive aggregate ownership with concurrency-safe cycle prevention

## Description

Resolve the recursive ownership deferral in RFC 724 (PR #935, rfc/rfc.md:445,456). Model a folder aggregate that may contain folders. A recursive type is legal when its instances form rooted, acyclic paths. Task 735 (#937) added owned entity identity, owner guards and aggregate version tracking. Preserve those guarantees.

## Propagation

likely

## Evidence

source/analyzers/timewarp-architecture-analyzers/generators/ownership-graph.cs:126,213 rejects same-type ownership with TWE022. skills/tw-aggregate-pattern/references/ownership-and-deletion.md:26 describes the lock hazard. Walking then locking can admit a cycle. Locking as traversal proceeds can deadlock.

## Checklist and acceptance criteria

- [x] Add a strict model fixture with an application-root container, top-level folders and nested folders. Generate domain operations, EF mappings and ownership metadata for an explicit rooted recursive shape. Enforce exactly one effective owner, either the container or a parent folder. Reject ambiguous or rootless declarations. Keep ordinary self-references separate.
- [x] Permit atomic organizational moves between valid parents and to or from the top level. Never persist a missing or double owner. Hollow diamond Restrict blocks deletion while children remain. Require explicit deletion or reassignment first. Preserve filled diamond cascade, deletion through the whole and prohibition on reparenting. Reject invalid composition shapes.
- [x] Protect inserts and moves at the PostgreSQL boundary including direct SQL. Collect affected ancestry, lock in stable ID order, re-read under lock and retry changed paths within the transaction or demonstrate equivalent serialization. Bound retries and fail atomically. Reject self-parenting, missing parents, descendant moves and longer cycles.
- [x] With separate PostgreSQL connections and synchronized transactions race A under B against B under A and a move against deletion or an ancestor move. Assert conflicting commits cannot both succeed, no hangs, and rollback preserves owners, versions and rooted ancestry. Include valid independent moves, deep paths, tracked EF and direct SQL checks from a fresh context.
- [x] Cover generator diagnostics, nonrecursive models, legacy behavior, self-associations and task 735 composition guards and concurrency. Document schema constraints, guard installation before writes, existing-data validation and rollback. Record targeted tests, clean dev build, template smoke and skill lint.

## Notes

729 considers bounded tenant structures independently. No dependency on cross-model resolution. Exclude migration automation and package releases.

## Session

- Created: 69390 (2026-12-31)
