## Goal (implementer restatement)

Generate FeedbackAttachment's structure as a non-root «Entity». It does not implement
`IAggregateRoot`. The hand-written EF configuration stays the source of the relationship.
The nested `Invariants` class is deleted in this same change. No generator task blocks it.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled"), folded in on 636.

Propagation: required

- Add the class model in `source/container-apps/web/features/feedback/`. Stereotype «Entity», not «AggregateRoot». The domain generator already emits a structural partial for a non-root «Entity» and does not emit `IAggregateRoot` or an `IEntityTypeConfiguration`.
- Keep `feedback-attachment-entity-type-configuration-infrastructure.cs`. It owns: - the optional foreign key to FeedbackItem with `OnDelete(Cascade)` (the cascade calls are   in that file) - the nullable `FeedbackItemId` converter - `Version` mapped and not marked as a concurrency token Do not replace this configuration with a generated one. Generated root mapping would drop the cascade and `AggregateVersionConvention` would make `Version` a token.
- Do not implement `IAggregateRoot`. A second root in `Features.Feedback` makes the `feedback` operation group ambiguous (TWA0043, warning, and warnings are errors).
- Delete the nested `Invariants` class. Link and unlink go through `ExecuteUpdateAsync` in `ef-feedback-attachment-store-infrastructure.cs`, so that class does not run on those writes. No save path should start running a validator for this type.
- Length constants. FileName and ContentType both carry a max length, so the emitter names them `FileNameMaxLength` and `ContentTypeMaxLength`. Update domain references in this change. Do not leave `MaxFileNameLength` and `MaxContentTypeLength` beside the generated names. `MaxBytes`, `MaxPerItem`, and `AllowedContentTypes` stay available to the rules. Contract validators keep the same numbers.
- Behavior of Create, Link, and Unlink stays. Pending visibility and the storage-key shape stay.
- `FeedbackAttachmentBytes` stays a plain row.
- Proof: the configuration still cascades, `Version` is still not a concurrency token, and existing attachment tests pass. `has-pending-model-changes` does not prove any of those. Prove the two link rejections separately: a wrong owner through the store's `TryLinkAsync` (the entity's `Link` has no owner to compare), and an empty item id through `Link`. Say which checks ran. `dev regenerate-generated` and commit the golden. Reconcile Design: the class is gone, so the region no longer calls it the save-time half. No task number and no since/until dating (TWA0054).

- «Entity» model and structural partial, no `IAggregateRoot`
- Hand-written configuration kept: cascade FK, nullable id converter, `Version` not a token
- Nested `Invariants` deleted; `ExecuteUpdateAsync` paths unchanged
- Length constants renamed once; bytes row untouched
- Checks named; golden committed

## Session

- Implementing 636-004 in the claimed worktree.

- Ramani rejects the external FeedbackItemId as an operation parameter (CM009). Link and Unlink remain hand-written. The generated constructor takes the nullable item id, so Create passes null for a pending upload.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T05:18:40Z
- Review oracle: claude (claude-opus-5-5), effort 2, roster general, session id not exposed, turn cap 120. Round 1, disposition accepted-exceptions — 2026-12-18
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 98e293c1-5433-4b46-a584-1c5095657c92, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-18T05:21:30Z

## Results

FeedbackAttachment now gets its structure and length constants from a non-root Ramani entity model. The hand-written EF configuration retains the optional cascading relationship, nullable converter and ordinary Version column. The unused nested validator is gone. The store still enforces ownership on conditional writes, and the entity rejects an empty item id.

### How to validate

- Smoke with `./bin/dev regenerate-generated`. Passed. Expect only the attachment structural partial under `goldens/domain-model/feedback-attachments/`.
- `./bin/dev build` passed with zero warnings and errors after fixing IDE0008 in the model test.
- Smoke with `./bin/dev test --no-build --max-parallel 1 source/container-apps/web/features/feedback/feedback-attachment-tests.cs source/container-apps/web/features/feedback/feedback-attachment-submit-tests.cs tests/container-apps/web/web-domain-tests/domain-model/feedback-attachments-model-definition-tests.cs tests/container-apps/web/web-infrastructure-tests/feedback-model-mapping-tests.cs`. All four passed in one invocation.
- `feedback-attachments-model-definition-tests.cs` passed via the domain project. Expect no runtime profile diagnostics.
- `feedback-model-mapping-tests.cs` passed via the infrastructure project. Expect a nullable converted item id, cascade delete and Version without a concurrency token.
- `feedback-attachment-tests.cs` passed. Expect Link_Should_RejectAnEmptyItemId to throw ArgumentException and leave the attachment pending.
- `feedback-attachment-submit-tests.cs` passed. Expect Link_Should_SucceedOnceAndOnlyForTheOwner to reject a different owner through TryLinkAsync, allow the owner once and reject a repeat.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review disposition

- Rounds: 1. Roster: general. Effort: 2.
- Final counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0 / 0 / 1; nit 0 / 0 / 0.
- Disposition: **accepted-exceptions**. M1 (suggestion, wontfix): the generated partial gives the
  attributes `private set` where they were get-only before. That comes from the domain emitter and also
  applies to Role. A read-only emitter option is generator work outside this task.
- No misread: the goal restatement matches `task.md`.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`,
  `review/disposition.md`.

## Review

- Round 1: Done
