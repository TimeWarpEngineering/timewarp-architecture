# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: b3c27e5bde633e20e21995871144a6675988b92f..da8c189b50bc11fce32b1846987857c343f0841b
- Round: 2
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:423

Violation. Single-valued self-associations previously allowed duplicate references. The generator now preserves cardinality and emits WithOne with an explicit dependent foreign key. The PostgreSQL regression verifies duplicate rejection and permits multiple null references.

### M2 — Severity: bug — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:92

Violation. PostgreSQL previously allowed direct updates of the composition owner. The generator now emits an owner-immutability trigger and an installation method. The strict teaching fixture installs it and verifies SQLSTATE 23514 and preservation of both original owners. M6 covers the missing installation instructions.

### M3 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/ownership-delete-behavior-tests.cs:77

Violation. The unloaded tracked deletion case previously exercised only bulk deletion. Separate tracked Remove and ExecuteDelete tests now verify foreign-key rejection and persisted rows and references from a fresh context.

### M4 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/ownership-delete-behavior-tests.cs:464

Violation. The PostgreSQL suite previously duplicated the strict mapping by hand. It now applies generated teaching configurations and typed IDs from the same models used by generator tests. Separate hand-written fixtures retain the optional deletion comparisons.

### M5 — Severity: bug — Status: fixed

- Location: kanban/in-progress/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/work.md:63

Violation. The earlier validation record lacked default template smoke and pinned skill lint. The updated record and logs show both passed, including compilation of the teaching project in the generated application.

### M6 — Severity: suggestion — Status: open

- Location: skills/tw-aggregate-pattern/references/ownership-and-deletion.md:32

Opportunity. The shipped guidance says direct SQL reparenting fails for strict models without explaining that the trigger requires installation. The checked-in teaching test proves EnsureCreated leaves the trigger absent until OrdersOwnershipGuards.Apply is called. Document the required {Model}OwnershipGuards.Apply(context.Database) step after table creation and before accepting writes, and explain how migration-based provisioning installs the equivalent SQL. Keep the existing before-and-after trigger assertions as executable evidence of this requirement.

## Reviewer notes

Reviewed the round-two delta against the original task, implementer restatement, five prior findings, generated EF configurations, PostgreSQL regression fixtures, template inclusion, architecture dependency declarations, and recorded gate results. The restatement matches the task. All five prior defects are resolved. The remaining guidance gap can leave a consumer unaware that EF schema creation alone does not install composition guards. No gates were rerun.
