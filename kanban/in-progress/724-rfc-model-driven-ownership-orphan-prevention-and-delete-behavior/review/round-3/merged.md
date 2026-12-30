# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: da8c189b50bc11fce32b1846987857c343f0841b..20603d087207d97afa824fb0b32c8d8ac338ecef
- Round: 3
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 5 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:423

Violation. Single-valued self-associations previously permitted duplicate references. The generator now emits WithOne with an explicit dependent foreign key. PostgreSQL regression coverage verifies duplicate rejection and multiple null references.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:92

Violation. Direct SQL previously permitted composition owner changes. The generated trigger and installation method enforce immutability. The PostgreSQL fixture verifies rejection with SQLSTATE 23514 and preservation of both original owners.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ownership-delete-behavior-tests.cs:77

Violation. The unloaded tracked deletion case previously exercised only bulk deletion. Separate Remove and ExecuteDelete tests now verify foreign-key rejection and persisted rows and references from a fresh context.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ownership-delete-behavior-tests.cs:464

Violation. The PostgreSQL suite previously duplicated strict mappings by hand. It now uses generated teaching configurations and typed IDs from the generator test models. Separate fixtures retain optional deletion comparisons.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/work.md:63

Violation. The earlier validation record omitted default template smoke and pinned skill lint. The updated record documents successful runs of both, including compilation of the teaching project in the generated application. The documentation fix also passed pinned skill lint.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-aggregate-pattern/references/ownership-and-deletion.md:32

Opportunity. The shipped guidance previously omitted the installation step required to prevent direct SQL reparenting. It now explains that EF schema creation leaves the trigger absent, specifies Apply after table creation and before writes, and documents migration installation using the generated Sql constant. The existing PostgreSQL assertions verify trigger absence before installation and presence afterward.

## Reviewer summary

Round 3 closed cleanly. All six earlier findings are fixed. The revised guidance explains how to install composition ownership guards after table creation and before writes, including migration-based provisioning. The recorded build, skill lint and audit passed. Existing PostgreSQL assertions support the guidance. No gates were rerun. Review disposition is recorded in work.md and left unstaged for the host.
