# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: b3c27e5bde633e20e21995871144a6675988b92f..da8c189b50bc11fce32b1846987857c343f0841b
- Round: 2
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 5 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:423

Violation. Single-valued self-associations previously allowed duplicate references. The generator now preserves cardinality and emits WithOne with an explicit dependent foreign key. The PostgreSQL regression verifies duplicate rejection and permits multiple null references.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:92

Violation. PostgreSQL previously allowed direct updates of the composition owner. The generator now emits an owner-immutability trigger and an installation method. The strict teaching fixture installs it and verifies SQLSTATE 23514 and preservation of both original owners. M6 covers the missing installation instructions.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ownership-delete-behavior-tests.cs:77

Violation. The unloaded tracked deletion case previously exercised only bulk deletion. Separate tracked Remove and ExecuteDelete tests now verify foreign-key rejection and persisted rows and references from a fresh context.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ownership-delete-behavior-tests.cs:464

Violation. The PostgreSQL suite previously duplicated the strict mapping by hand. It now applies generated teaching configurations and typed IDs from the same models used by generator tests. Separate hand-written fixtures retain the optional deletion comparisons.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/work.md:63

Violation. The earlier validation record lacked default template smoke and pinned skill lint. The updated record and logs show both passed, including compilation of the teaching project in the generated application.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-aggregate-pattern/references/ownership-and-deletion.md:32

Opportunity. The shipped guidance says direct SQL reparenting fails for strict models without explaining that the trigger requires installation. The checked-in teaching test proves EnsureCreated leaves the trigger absent until OrdersOwnershipGuards.Apply is called. Document the required {Model}OwnershipGuards.Apply(context.Database) step after table creation and before accepting writes, and explain how migration-based provisioning installs the equivalent SQL. Keep the existing before-and-after trigger assertions as executable evidence of this requirement.

## Reviewer summary

Round 2 verified the fixes for M1–M5 against the implementation and recorded validation. The build, focused generator and PostgreSQL tests, skill lint, default template smoke, and audit passed. One new finding remains. The shipped guidance omits the explicit trigger installation step required to prevent composition reparenting. I recorded the disposition in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M6
