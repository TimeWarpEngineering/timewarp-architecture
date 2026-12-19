# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ae54acdce3bfe4fb147934a9c5cb48529db9222f..b7c923ec79f5269ee79cb932b17604603b9d8869
- Round: 1
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: kanban/in-progress/638-model-the-identity-entities-and-the-plain-rows-with-ramani/work.md:65

Violation. The gap inventory incorrectly rules out store-owned Version. The domain emitter calls base(id), which initializes Version to zero. Principal, Credential and SiteSettings snapshots require base(id, version), and Version has a private setter. Omitting IAggregateRoot prevents automatic increments but does not preserve snapshot versions. Add version-aware construction to a generator child before all three ports and require tests that round-trip nonzero versions and reject stale updates.

### M2 — Severity: bug — Status: open

- Location: kanban/to-do/638-001-add-a-row-stereotype-for-modelled-persistence-rows/task.md:29

Violation. The row generator requires a private constructor, while 638-007 directs external stores to construct the rows and 638-009 and 638-010 retain existing public constructor contracts. The feedback and avatar stores currently invoke those constructors directly. Specify an accessible constructor option or explicit factories and caller changes for each affected port. Add generator and consumer coverage for the chosen construction paths and existing validation.

### M3 — Severity: bug — Status: open

- Location: kanban/to-do/638-007-port-the-principal-role-and-scope-rows-to-ramani-rows/task.md:24

Violation. The port requires holders in the existing row namespaces and preservation of those namespaces, but domain-model-reader.cs appends .Domain. The namespace override belongs to 638-004, which explicitly keeps web models under .Domain and is absent from the row dependencies. This also affects the other rows whose existing partials and configurations use distinct namespaces. Define row namespace placement in 638-001 or extend 638-004 and order it before the affected ports. Assert emitted fully qualified row and configuration names against the existing consumers.

### M4 — Severity: bug — Status: open

- Location: kanban/in-progress/638-model-the-identity-entities-and-the-plain-rows-with-ramani/work.md:159

Violation. The recorded gates omit dev template-smoke even though the change modifies shipped template source and skills. The identity project is excluded from generated apps, so the repository build alone does not exercise the generated consumer arrangement. Run the default template smoke gate and record its result in Results and How to validate. No feature flag or template symbol change requires the matrix.

## Reviewer notes

The implementer restatement matches the original task. The identity project compiles the generated profile under its own namespace, keeps Ramani private and compile-only, and leaves the existing EF mappings unchanged. All twelve remaining types have planned placements. Inspection of the generator, entity constructors, snapshot stores, row consumers and child dependencies exposed missing version-aware construction, incompatible row construction and unresolved namespace placement. The recorded validation also lacks the required default template smoke result.
