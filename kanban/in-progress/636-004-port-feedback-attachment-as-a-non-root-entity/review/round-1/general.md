# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** branch vs `master`: `feedback-attachments-model.cs`, `feedback-attachment-domain.cs`,
`feedback-attachment-entity-type-configuration-infrastructure.cs`, `feedback-attachment-names-domain.cs`,
`feedback-attachment-tests.cs`, `feedback-attachments-model-definition-tests.cs`, and the golden
`goldens/domain-model/feedback-attachments/feedback-attachment.g.cs`. Call sites and tests read:
`feedback-attachment-rules-contracts.cs`, `upload-feedback-attachment-*`, `feedback-attachment-submit-tests.cs`,
`web-infrastructure-tests/feedback-model-mapping-tests.cs`, `domain-model-emitter.cs`.

## Summary

The change moves FeedbackAttachment's structure into a non-root «Entity» class model. The generated
partial (golden) derives `Entity<FeedbackAttachmentId>`, has no `IAggregateRoot`, and the generator emits
no EF configuration for it. The hand-written configuration keeps the cascade FK, the nullable converter and
a non-token `Version`, and the existing `feedback-model-mapping-tests.cs` asserts all three. The nested
`Invariants` class is gone, with no remaining reference. `MaxFileNameLength`/`MaxContentTypeLength` on the
domain type are replaced once by the generated `FileNameMaxLength`/`ContentTypeMaxLength`. The contract
`FeedbackAttachmentRules.MaxFileNameLength` keeps 200 and stays locked by `Limits_Should_MatchBetweenContractAndDomain`.
Create, Link, Unlink and the storage-key shape are unchanged; `Create` passes `null` for the item id. The
two link rejections are proven separately: wrong owner via `TryLinkAsync` in
`feedback-attachment-submit-tests.cs:44`, and empty id via the new `Link_Should_RejectAnEmptyItemId`. The
Design region no longer mentions a save-time validator half. Risk is low. The one observation is a type-level loss
that comes from the generator and is not specific to this change.

The goal restatement in `work.md` copies the task's Description and Requirements verbatim. No misread.

## Issues

### Issue 1 — Severity: suggestion
- File: goldens/domain-model/feedback-attachments/feedback-attachment.g.cs:33
- Description: Opportunity (types over discipline). Before the change, `OwnerPrincipalId`, `FileName`,
  `ContentType`, `Size`, `StorageKey` and `UploadedAt` were get-only, so the compiler kept them immutable
  after construction. The generated partial gives every non-derived attribute `{ get; private set; }`
  (`domain-model-emitter.cs:142`), so they can now be reassigned from inside the class. Trigger: a
  future method on the hand-written partial assigns `StorageKey`. Impact: the storage-key shape rule
  ("{owner:N}/{attachment:N}") now depends on review discipline rather than the type. No code in the
  diff does that today.
- Suggestion: Give the domain generator a read-only attribute marker (for example a UML
  `isReadOnly` property on the Ramani attribute) that emits `{ get; }`, and use it here and on Role. That
  generator change is outside this task's scope ("The domain generator already emits a structural
  partial"). Recurrence: the generator option itself.
- Status: open
