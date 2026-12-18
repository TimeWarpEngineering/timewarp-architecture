# Emit enum-as-string and private value-object constructors

## Parent

636

## Description

Teach the domain profile and the generators the two facets FeedbackItem's activity value
object needs and the current emitters refuse (TWE021): an enum stored as a string with a max
length, and an owned value object whose key is a subset of its attributes, with optional
attributes, derived members, and a private constructor. This task does not port FeedbackItem.
636-006 does that.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled"), folded in on 636.
`EmitValueObject` in `domain-model-emitter.cs` writes `public sealed partial record` and a
public constructor. `FeedbackActivity`'s constructor is private
(`feedback-activity-domain.cs`). A public constructor is not an acceptable stand-in.

Propagation: required

## Requirements

- G4. An enum attribute stored as a string, with a max length. The consumer shape is the
  feedback status, severity, and activity-kind columns.
- G5. An owned value object that:
  - uses a subset of its attributes as the key (FeedbackActivity's key is the owner id plus
    `Sequence`, not every attribute)
  - has optional attributes
  - has derived members the generator declares and does not write a body for
  - has a private constructor. The emitter must not write a public one. Internal factories
    stay hand-written on the partial.
- A model that uses these compiles. Keep the two kinds of gap apart (`skills/tw-aggregate-pattern`,
  "Refused vs. not expressible"):
  - The reader's TWE021 for an optional or derived «ValueObject» attribute is what G5 lifts.
    Reader errors this task does not lift stay TWE021, among them a single-valued owned part
    (OwnsOne).
  - Enum storage, a subset key, and constructor visibility have no profile tag today, so a model
    that omits them compiles clean and the emitter writes EF's enum default, an every-attribute
    key, and a public constructor. The tests prove G4 and G5 by asserting the generated
    configuration and constructor, not by a clean build.
  - Still not expressible after this task, with no diagnostic: generated EF configuration for a
    non-root «Entity», copy-on-get `byte[]`, shadow properties, and check constraints. Do not
    claim they are TWE021.
  - Indexes, column defaults, and a jsonb string list are 636-002; do not remove them if that
    task has merged, and do not re-implement them here.
- Tests live with the analyzers (Jaribu). One test compiles a value object and asserts the
  generated constructor is private. One test asserts enum-as-string and the max length on the
  configuration. One asserts the generated owned key is the subset the model names. One asserts
  a reader error this task does not lift is still TWE021.
- Update "Refused vs. not expressible" in `skills/tw-aggregate-pattern`: take enum storage,
  the subset value-object key, and constructor visibility out of *Not expressible*, and take the
  optional or derived «ValueObject» attribute out of *Refused*. Check both lists against this
  task's generated-output and TWE021 tests, so each facet sits in exactly one place. Run
  `dev lint-skills`. Run `dev regenerate-generated` when a golden changes.

## Checklist

- [x] Profile stereotypes and emitter support for G4 and G5, including a private constructor
- [x] Analyzer test that the generated value-object constructor is private
- [x] TWE021 still refuses the reader errors this task does not lift; generated mapping and key asserted
- [x] Skill section "Refused vs. not expressible" updated; `dev lint-skills`

## Session

- Created: 2777564 (2026-12-18)

## Notes

- Parent 636. No `## Depends on`. 636-006 waits on this id and on 636-002.
- Out of scope: porting FeedbackItem, and changing `FeedbackActivity` itself.
