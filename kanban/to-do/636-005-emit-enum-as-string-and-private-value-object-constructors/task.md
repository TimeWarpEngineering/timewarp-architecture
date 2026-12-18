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
- A model that uses these compiles. Shapes this task does not add still fail TWE021. Still
  refused: generated EF configuration for a non-root «Entity», copy-on-get `byte[]`, shadow
  properties, check constraints, and OwnsOne. Indexes, column defaults, and a jsonb string
  list are 636-002; do not remove them if that task has merged, and do not re-implement them
  here.
- Tests live with the analyzers (Jaribu). One test compiles a value object and asserts the
  generated constructor is private. One test asserts enum-as-string and the max length on the
  configuration.
- Update the TWE021 bullet in `skills/tw-aggregate-pattern` so it no longer says these facets
  are refused. Run `dev lint-skills`. Run `dev regenerate-generated` when a golden changes.

## Checklist

- [ ] Profile stereotypes and emitter support for G4 and G5, including a private constructor
- [ ] Analyzer test that the generated value-object constructor is private
- [ ] TWE021 still refuses the shapes this task does not add
- [ ] Skill bullet updated; `dev lint-skills`

## Session

- Created: 2777564 (2026-12-18)

## Notes

- Parent 636. No `## Depends on`. 636-006 waits on this id and on 636-002.
- Out of scope: porting FeedbackItem, and changing `FeedbackActivity` itself.
