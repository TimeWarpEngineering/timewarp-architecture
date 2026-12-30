# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5e75a0e92476a71d85feb815b0bd6c334d1659ac..b3c27e5bde633e20e21995871144a6675988b92f
- Round: 1
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 5 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:353

Violation. The checked-in SelfAssociationModel declares 0..1 at both ends, but EmitForeignKeys always emits WithMany(). Multiple tenants can therefore reference the same tenant despite the single-valued inverse. Preserve the resolved cardinality and emit a one-to-one mapping with a unique FK for this shape, or reject unsupported cardinalities. Extend the self-association test to verify uniqueness and reject a duplicate reference.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:177

Violation. The teaching model generates an owned Line whose OrderId is part of its primary key. PostgreSQL still permits updating that column to another existing order. The implementation explicitly acknowledges this bypass and omits the forbidden-reparent test, although the settled composition matrix forbids reparenting and the task includes direct SQL. Enforce owner immutability for strict compositions at the database boundary or reject the shape until enforcement exists. Add a direct-SQL regression that verifies rejection and the original owner and row survive.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ownership-delete-behavior-tests.cs:69

Violation. UnloadedDelete_Should_RejectAndKeepTheOrder uses ExecuteDeleteAsync, which bypasses tracking. The task separately requires tracked unloaded graphs and ExecuteDelete. Add a fresh context that loads only the principal, calls Remove and SaveChangesAsync, checks the database FK failure, and verifies the principal, dependent, owned line and FK values from another context. Retain the bulk-delete case separately.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ownership-delete-behavior-tests.cs:311

Violation. The PostgreSQL suite builds a second mapping by hand, while the generator tests compile and search emitted text. The database assertions therefore never exercise the generated configuration, typed-ID conversions or generated relationship cardinality. This leaves the two mappings free to drift despite the repository rule requiring generation or a build check when facts must agree. Apply the generated strict teaching configuration in an integration fixture and exercise its constraints and persisted rows. Keep the independent EF comparison fixtures for behaviors the generator deliberately excludes.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/work.md:43

Violation. The change ships domain-profile source, infrastructure tests and aggregate guidance in generated apps. The validation record contains no template-smoke result and says skill lint was not run because the pinned CLI was unavailable. Record the default template-smoke result and obtain the pinned skill-lint result from a provisioned environment or CI. Keep both checks in the validation record for changes to shipped template content and skills.

## Reviewer summary

Round 1 reviewed the RFC, generator changes, EF mappings, tests, guidance and recorded validation. The implementer’s restatement matches the task. Five open findings require a fix pass. The recorded build, focused tests and audit passed. Skill lint was unavailable, and template smoke was not recorded. I did not rerun gates. The review disposition is recorded in work.md and left unstaged for the host.

## Reviewer detail

fix pass needed for open findings M1 M2 M3 M4 M5
