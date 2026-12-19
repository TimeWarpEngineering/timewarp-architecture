# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2bec62eaaf053e3ca8c7044056ceea7e0de6eac8..65a434ba66e1737e6c455d653dc888c0f9093448
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Reviewer summary

I reviewed task 638-009, round 1 at effort 2 with the general axis, over f74a1a0a0..65a434ba6. The change ports FeedbackAttachmentBytes to a Ramani «Row». I found nothing to fix, so the disposition is clean.

What the change does:
- The new model `FeedbackAttachmentBytesModel` (feedback-attachment-bytes-model.cs) generates the row and its EF mapping. The key is StorageKey with max length 80, Content is a required bytea column, and the row has no foreign key. Both properties are ReadOnly, so they stay get-only.
- The public constructor became a generated private one. A hand-written `Create` factory keeps the old checks (it refuses a blank key and a null payload), and the EF blob store now calls it.
- The hand-written configuration is deleted. The generated one keeps TableName and SchemaName (both "feedback_attachment_bytes" / "feedback"), the key is still never generated, and the column types match the old mapping.
- The key length now has one source: the generated `FeedbackAttachmentBytes.StorageKeyMaxLength`. `FeedbackAttachmentEntityTypeConfiguration.StorageKeyMaxLength` points at it, so callers that use that name still work.
- Both new goldens are committed, and the type's Design region now says the model generates it.

I checked the implementer's restatement in work.md against task.md. It copies the task word for word, so there was no misread to record. The Notes say what the port checked: the constructor's accessibility (public to private, which is the one change the task names), the public members (get-only properties kept, the new SchemaName and StorageKeyMaxLength constants), and that the type has no Version member. That is what the task's proof requirement asks for.

Other checks:
- No file still mentions the deleted file names.
- The paragraph about this row in PostgresDbContext's Design region is still correct.
- The tw-aggregate-pattern skill already lists FeedbackAttachmentBytes as a plain row.
- The template already leaves out the feedback slice, the feedback-*-model-definition-tests.cs files, and goldens/domain-model/** when postgres is off.
- The new test file follows the same pattern as the ledger model's definition test.

Gates: I ran no build, test, or audit, and no targeted command. I relied on the implementer's record in work.md:
- `dev build` clean.
- The three targeted test files: 16 tests passed, covering the Definition() check, the Create guards, and blob-port write, read, replace and delete against Postgres.
- `dotnet ef migrations has-pending-model-changes`: no changes.
- `dev regenerate-generated` wrote the goldens.
- `dev template-smoke` passed.
- `ganda repo audit --fix` passed.

That record covers the change.

Two things I saw and chose not to raise:
- The model writes the schema "feedback" as a literal. That repeats the literal in the feedback-items model, the same way other models repeat "identity". The task only asks to keep SchemaName, and the pending-model check would catch drift.
- One line break in the Design region is awkward. It is cosmetic.

Kitchen: I added the review disposition under `## Results` (a `### Review` subsection) and a reviewer line under `## Session` in work.md. Both are unstaged for the host. Next for the walk: commit the kitchen, then the PR and merge.
