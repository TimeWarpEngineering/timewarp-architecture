## Goal (implementer restatement)


Model `FeedbackAttachmentBytes` (`features/feedback/feedback-attachment-bytes-infrastructure.cs`) as a «Row» keyed by `StorageKey`, with `Content` as `bytea`. The blob port stays its writer and there is still no foreign key to the attachment row.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required


- Model holder in the feedback slice. The key keeps the attachment's storage key max length (today it reads `FeedbackAttachmentEntityTypeConfiguration.StorageKeyMaxLength`; keep one source for that number).
- The public constructor becomes the generated private constructor (638-001). The hand-written partial adds `Create(string storageKey, byte[] content)`, which keeps refusing a blank key and a null payload, and `ef-feedback-attachment-blob-store-infrastructure.cs` calls it instead of `new(key, content)`. The row and its configuration stay in `TimeWarp.Architecture.Features.Feedback.Infrastructure` (the holder namespace).
- Tests: `Create` refuses a blank key and a null payload, and the existing feedback persistence test still writes and reads the bytes through the blob port.
- The generated configuration replaces the hand-written one and keeps `TableName` and the feedback `SchemaName`.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).



## Session

Implementing 638-009 in the claimed task worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T08:27:22Z
- Review oracle round 1: Claude Opus 5.5 (claude-opus-5-5), body tw-implementation-review, effort 2, roster general, turn cap 120 — clean, 0 findings (2026-12-19)
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 86d90783-71bd-4ec7-bc08-7fcf288619fa, max-turns 120, artifacts verdict.json — 2026-12-19T08:29:38Z

## Review

- Round 1: Done

## Notes

The row partial moves into web-domain to compile alongside the generated constructor. Both the row and configuration retain the Feedback.Infrastructure namespace. The original public (string storageKey, byte[] content) constructor becomes private, and Create has the same parameters and guards. The first generation added private setters, so both attributes now use ReadOnly to preserve the get-only properties and their compiler backing fields. Neither version has a Version member or identity base.

The mapping retains Configure and TableName. SchemaName is now a generated constant with the same feedback value. The generated row exposes StorageKeyMaxLength, and the existing attachment configuration constant aliases it. The key is still never generated. Content is required bytea with no foreign key. No template exclusion change is needed because the feedback slice and feedback-*-model-definition-tests.cs are already excluded without PostgreSQL.

## Results

FeedbackAttachmentBytesModel generates the PostgreSQL row and mapping for feedback attachment bytes. The blob store now calls Create to reject blank storage keys and null payloads. The payload and metadata mappings share one key length. PostgreSQL round trips passed and EF found no schema changes.

### How to validate

- Smoke with `./bin/dev build`. Expect zero errors and warnings. Passed after correcting the test import and factory call style.
- Smoke with `./bin/dev test tests/container-apps/web/web-domain-tests/domain-model/feedback-attachment-bytes-model-definition-tests.cs tests/container-apps/web/web-infrastructure-tests/feedback-postgres-persistence-tests.cs tests/container-apps/web/web-server-integration-tests/features/feedback/feedback-attachment-blob-mode-tests.cs`. Expect 16 passing tests with no skips. All three files are project tests without JARIBU_MULTI guards.
  - `feedback-attachment-bytes-model-definition-tests.cs` passed 3 checks for Definition and factory guards.
  - `feedback-postgres-persistence-tests.cs` passed 8 cases including replacement, readback and deletion through the blob port.
  - `feedback-attachment-blob-mode-tests.cs` passed 5 store selection cases.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` found no changes since the last migration.
- `./bin/dev regenerate-generated` produced the two feedback-attachment-bytes goldens. Expect a private constructor, get-only properties and a required bytea column.
- `./bin/dev template-smoke` passed the default generated app build, standalone tests and all 724 aggregated cases.
- `ganda repo audit --fix` passed 47 checks with no failures or warnings.

### Review

- Round 1, effort 2, roster `general` (review oracle, Claude Opus 5.5), reviewed `65a434ba66e1737e6c455d653dc888c0f9093448`.
- Findings: 0 (bug 0, suggestion 0, nit 0). Disposition: `clean`.
- Paths: `review/review-framework.md`, `review/round-1/` (host-written `general.md`, `merged.md`, `verdict.json`).
- No gates re-run by the reviewer; the record above covers build, the three targeted test files, `has-pending-model-changes`, regenerate, template-smoke, and audit.
