# Port FeedbackAttachmentBytes to a Ramani row

## Parent

638

## Depends on

- 638-001
- 638-002

## Description

Model `FeedbackAttachmentBytes` (`features/feedback/feedback-attachment-bytes-infrastructure.cs`)
as a «Row» keyed by `StorageKey`, with `Content` as `bytea`. The blob port stays its writer and
there is still no foreign key to the attachment row.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- Model holder in the feedback slice. The key keeps the attachment's storage key max length
  (today it reads `FeedbackAttachmentEntityTypeConfiguration.StorageKeyMaxLength`; keep one
  source for that number).
- The public constructor becomes the generated private constructor (638-001). The hand-written
  partial adds `Create(string storageKey, byte[] content)`, which keeps refusing a blank key and a
  null payload, and `ef-feedback-attachment-blob-store-infrastructure.cs` calls it instead of
  `new(key, content)`. The row and its configuration stay in
  `TimeWarp.Architecture.Features.Feedback.Infrastructure` (the holder namespace).
- Tests: `Create` refuses a blank key and a null payload, and the existing feedback persistence
  test still writes and reads the bytes through the blob port.
- The generated configuration replaces the hand-written one and keeps `TableName` and the
  feedback `SchemaName`.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).

## Checklist

- [x] Model and partial
- [x] Generated configuration; one source for the key length
- [x] Pending-model check and blob port tests
- [x] Golden committed; Design region reconciled

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. Depends on 638-001 and 638-002.
- Public constructor to a private constructor and a `Create` factory is the member change this
  port names.
