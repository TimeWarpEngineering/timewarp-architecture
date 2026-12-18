# Port FeedbackAttachment as a non-root entity

## Parent

636

## Description

Generate FeedbackAttachment's structure as a non-root «Entity». It does not implement
`IAggregateRoot`. The hand-written EF configuration stays the source of the relationship.
The nested `Invariants` class is deleted in this same change. No generator task blocks it.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled"), folded in on 636.

Propagation: required

## Requirements

- Add the class model in `source/container-apps/web/features/feedback/`. Stereotype «Entity»,
  not «AggregateRoot». The domain generator already emits a structural partial for a non-root
  «Entity» and does not emit `IAggregateRoot` or an `IEntityTypeConfiguration`.
- Keep `feedback-attachment-entity-type-configuration-infrastructure.cs`. It owns:
  - the optional foreign key to FeedbackItem with `OnDelete(Cascade)` (the cascade calls are
    in that file)
  - the nullable `FeedbackItemId` converter
  - `Version` mapped and not marked as a concurrency token
  Do not replace this configuration with a generated one. Generated root mapping would drop
  the cascade and `AggregateVersionConvention` would make `Version` a token.
- Do not implement `IAggregateRoot`. A second root in `Features.Feedback` makes the `feedback`
  operation group ambiguous (TWA0043, warning, and warnings are errors).
- Delete the nested `Invariants` class. Link and unlink go through `ExecuteUpdateAsync` in
  `ef-feedback-attachment-store-infrastructure.cs`, so that class does not run on those writes.
  No save path should start running a validator for this type.
- Length constants. FileName and ContentType both carry a max length, so the emitter names
  them `FileNameMaxLength` and `ContentTypeMaxLength`. Update domain references in this change.
  Do not leave `MaxFileNameLength` and `MaxContentTypeLength` beside the generated names.
  `MaxBytes`, `MaxPerItem`, and `AllowedContentTypes` stay available to the rules. Contract
  validators keep the same numbers.
- Behavior of Create, Link, and Unlink stays. Pending visibility and the storage-key shape stay.
- `FeedbackAttachmentBytes` stays a plain row.
- Proof: the configuration still cascades, `Version` is still not a concurrency token, and
  existing attachment tests pass. `has-pending-model-changes` does not prove any of those.
  Prove the two link rejections separately: a wrong owner through the store's `TryLinkAsync`
  (the entity's `Link` has no owner to compare), and an empty item id through `Link`.
  Say which checks ran. `dev regenerate-generated` and commit the golden. Reconcile Design:
  the class is gone, so the region no longer calls it the save-time half. No task number and
  no since/until dating (TWA0054).

## Checklist

- [x] «Entity» model and structural partial, no `IAggregateRoot`
- [x] Hand-written configuration kept: cascade FK, nullable id converter, `Version` not a token
- [x] Nested `Invariants` deleted; `ExecuteUpdateAsync` paths unchanged
- [x] Length constants renamed once; bytes row untouched
- [x] Checks named; golden committed

## Session

- Created: 2777564 (2026-12-18)

## Notes

- Parent 636. No `## Depends on`.
- Out of scope: FeedbackItem (636-006) and any generated EF configuration for a non-root entity.
