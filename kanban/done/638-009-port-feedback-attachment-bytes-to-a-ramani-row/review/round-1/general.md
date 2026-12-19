# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2bec62eaaf053e3ca8c7044056ceea7e0de6eac8..65a434ba66e1737e6c455d653dc888c0f9093448
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

I read the whole diff f74a1a0a0..65a434ba6 against task.md and the implementer's restatement. The restatement copies the task word for word, so there is no misread. I applied the tw-review-standards rubric.

Correctness: the generated private constructor and get-only properties, together with the hand-written Create factory, keep the old guards. The old constructor checked the key with ArgumentException.ThrowIfNullOrWhiteSpace and the payload with ArgumentNullException.ThrowIfNull. Create does the same, and the new tests assert the parameter names. The blob store now calls Create. The generated mapping matches the deleted one: table feedback_attachment_bytes in schema feedback, key StorageKey with max length 80 and ValueGeneratedNever, Content as required bytea, no foreign key. The one addition is .IsRequired() on the key, which the non-nullable string already implied. has-pending-model-changes came back clean, which confirms this.

One source of truth: the key length is the literal 80 in the model only. FeedbackAttachmentEntityTypeConfiguration.StorageKeyMaxLength points at the generated constant, so callers keep the same name.

Placement: the row partial moved to a -domain file so it compiles next to the generated constructor. It keeps the Feedback.Infrastructure namespace, as the task asks. This matches the ledger and protected-secret Row ports.

Stale references: none. PostgresDbContext's Design region and the tw-aggregate-pattern plain-row list stay accurate. The template exclusions already cover the slice, the test file pattern and goldens/domain-model/**.

Regions: the Design region was reconciled with the model, and comments stay inside the Purpose and Design regions.

Proof record: work.md lists build, the three targeted test files (16 passed), has-pending-model-changes, regenerate-generated, template-smoke and audit. The Notes say what was checked for constructor accessibility, public members and Version. The record is enough. I ran no gates.

Result: no findings.
