# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 630b33f3659c6db5c12323edc5356ee57080f999..c7d8e57d13b4e77257772abcef6f588244e745bd
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs:16

The Design regions that state each generator's output shape were not updated for the new facet. The domain-model-emitter.cs Design region (lines 16-21) still lists only 'public get / private set properties except for get-only «ReadOnly» attributes' and stored-attribute constructor assignment. It does not mention the third shape this change adds: a private readonly backing field named by «Column» CopyOnGetField, assigned with `this.<field>` in the constructor, plus an expression-bodied getter that returns a copy (`[..]`, or `?[..]` when optional). The entity-type-configuration-emitter.cs Design region (around line 30) walks through the mapping call by call but does not mention HasColumnType("bytea") for byte[] attributes or HasField(<field>).UsePropertyAccessMode(Field) for copy-on-get attributes. Under the evidence policy, Design regions are where intent is read from, so these regions now drift from what the code emits. Fix: add one sentence to each Design region. In the domain emitter: CopyOnGetField emits a readonly field, constructor assignment through `this.`, and a copying getter; the caller hands over the array. In the configuration emitter: byte[] maps to bytea, and copy-on-get adds HasField and field access mode.

## Reviewer notes

Reviewed the whole diff against task.md and the implementer's restatement (they match; no misread). Files reviewed: the profile tag and its Design text, the reader's validation, the DomainAttribute record, both emitters, the row tests, and the skill edits. Correctness holds. The field is declared only for constructor attributes, and derived attributes cannot reach the copy getter because the reader refuses «Column» on a derived attribute. An optional byte[] uses `?[..]`. EF binds the constructor parameter to the property by name, so the readonly field does not block materialization. The bytea mapping applies only to byte[] attributes, and no existing golden contains byte[], so `goldens/domain-model` is unaffected. Every requirement in the spec is covered by an assertion: the field, the constructor and the getter for both facets, the mapping text on the «Row», no configuration for the non-root «Entity», and the refusal of a non-byte[] attribute. The recorded gates (build, targeted test, lint-skills, audit) cover the change. The one gap is drift in the Design regions of both emitters, which do not describe the new field, getter, and mapping shapes (M1).
