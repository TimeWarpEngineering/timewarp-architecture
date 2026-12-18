# Port FeedbackItem to a Ramani model

## Parent

636

## Description

Move FeedbackItem's structure onto a Ramani class model once the generators emit enum-as-string
and an owned value object with a private constructor. Behavior stays hand-written. This port
is last: it needs those facets. The schema stays the same, or the migration says why it moved.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled"), folded in on 636.

Propagation: required

## Depends on

- 636-002
- 636-005

## Requirements

- Add the class model in `source/container-apps/web/features/feedback/`, slice namespace, same
  holder shape as Role. «AggregateRoot» for FeedbackItem. FeedbackActivity is an owned
  «ValueObject».
- `feedback-item-domain.cs` becomes the hand-written partial: `File`, the named mutations,
  `Append`, and `Invariants`. Do not change those rules. Activity factories stay internal.
- `FeedbackActivity`'s constructor stays private. A public constructor is not an acceptable
  API change. G5 (636-005) is what makes the private constructor generatable. The key stays
  the owner id plus `Sequence`, not every attribute. Optional activity fields stay optional.
  Derived members stay hand-written bodies on the partials the generator declares.
- Enum columns stay strings with the max lengths the hand-written configuration uses.
- `Version` stays a concurrency token because FeedbackItem is `IAggregateRoot`.
- Do not model FeedbackAttachment here. 636-004 does that, as a non-root «Entity», and its
  configuration stays hand-written. Do not take the attachment into this aggregate.
- The edge to 636-002 is the breakdown order from 636: this port waits until both generator
  tasks have merged. FeedbackItem does not itself need a new jsonb string list. Do not invent
  one.
- Proof: `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why.
  That command does not prove the constructor is private or that `Version` is a concurrency
  token. Say which of those this port checked. Existing feedback tests pass.
  `dev regenerate-generated` and commit the golden.
- Reconcile Design regions once the model exists. No task number and no since/until dating
  (TWA0054).

## Checklist

- [x] Class model, private `FeedbackActivity` constructor, hand-written behavior
- [x] Enum-as-string columns and the subset key match the current mapping
- [x] `Version` still a concurrency token; attachment left to 636-004
- [x] Pending-model check and the constructor check, existing tests, golden committed

## Session

- Created: 2777564 (2026-12-18)

## Notes

- Parent 636. Blocked until 636-002 and 636-005 have merged to the default branch.
- Out of scope: FeedbackAttachment's configuration and its `Invariants` deletion (636-004).
