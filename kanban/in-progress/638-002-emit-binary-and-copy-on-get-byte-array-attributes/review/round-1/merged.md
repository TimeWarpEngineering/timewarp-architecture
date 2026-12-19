# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 630b33f3659c6db5c12323edc5356ee57080f999..c7d8e57d13b4e77257772abcef6f588244e745bd
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs:16

The Design regions that state each generator's output shape were not updated for the new facet. The domain-model-emitter.cs Design region (lines 16-21) still lists only 'public get / private set properties except for get-only «ReadOnly» attributes' and stored-attribute constructor assignment. It does not mention the third shape this change adds: a private readonly backing field named by «Column» CopyOnGetField, assigned with `this.<field>` in the constructor, plus an expression-bodied getter that returns a copy (`[..]`, or `?[..]` when optional). The entity-type-configuration-emitter.cs Design region (around line 30) walks through the mapping call by call but does not mention HasColumnType("bytea") for byte[] attributes or HasField(<field>).UsePropertyAccessMode(Field) for copy-on-get attributes. Under the evidence policy, Design regions are where intent is read from, so these regions now drift from what the code emits. Fix: add one sentence to each Design region. In the domain emitter: CopyOnGetField emits a readonly field, constructor assignment through `this.`, and a copying getter; the caller hands over the array. In the configuration emitter: byte[] maps to bytea, and copy-on-get adds HasField and field access mode.

## Reviewer summary

Round 1 review of task 638-002 at c7d8e57d1 (diff 8aa8045b6..HEAD, 113 lines; effort 1, general axis only). The change adds a `CopyOnGetField` tag to «Column» in the shared domain profile and documents it in the profile's Design region. The reader validates the tag: it needs a byte[], no value object, no OmitFromConstructor, a valid non-keyword identifier, and a name that differs from the attribute. The domain emitter writes a private readonly field, assigns it with `this.<field> = <param>` in the constructor, and adds an expression-bodied getter that returns a copy (`field[..]`, or `field?[..]` when optional). The EF configuration emitter maps every byte[] as `HasColumnType("bytea")` and adds `HasField(...).UsePropertyAccessMode(Field)` for copy-on-get attributes. The row tests cover a plain `Bytes` and a copy-on-get `Handle` on a «Row», including the mapping text, and a copy-on-get `PublicMaterial` on a non-root «Entity` with no configuration generated. A refusal test covers a string attribute. In `tw-aggregate-pattern`, copy-on-get byte[] moves out of *Not expressible* and out of the Credential pre-port gaps, and a Binary storage bullet is added. The implementer's restatement matches task.md, so no misread is recorded. The recorded gates cover the change: `dev build` with 0 warnings, the targeted row-test file, `dev lint-skills`, and `ganda repo audit --fix`. I ran no build, test, or audit. Derived attributes cannot reach the copy getter, because the reader already refuses «Column» on a derived attribute. EF binds the constructor parameter `handle` to `Handle`, so a readonly field does not block materialization. One open finding (M1, suggestion): the Design regions of both emitters still describe the old property and mapping shapes and do not mention the readonly field, the copying getter, or the bytea and HasField mapping. A short fix pass that updates those two Design regions closes it.

## Reviewer detail

fix pass needed for open findings M1
