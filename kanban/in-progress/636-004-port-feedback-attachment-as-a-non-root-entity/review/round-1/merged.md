# Round 1 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 1 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: wontfix
- File: goldens/domain-model/feedback-attachments/feedback-attachment.g.cs:33
- Description: Six attributes that were get-only before the port are now `{ get; private set; }`, because
  the domain emitter writes that for every non-derived attribute (`domain-model-emitter.cs:142`).
  Immutability after construction, including the storage-key shape, now rests on discipline inside the class.
  Nothing in the diff assigns them.
- Suggestion: a read-only attribute option in the domain generator that emits `{ get; }`, applied
  here and on Role.
- Source: general
- Disposition notes: wontfix on this task (review oracle, 2026-12-18). The behavior belongs to the
  generator, Role has it too, and the task fixes the generator as given. Changing the emitter is
  generator work outside 636-004's scope. The class's own methods (Create, Link, Unlink) assign none of
  these properties. The follow-up belongs to the parent 636 generator track if wanted.

## Duplicates / conflicts

- None (single reviewer).

## Evidence

- No screenshots were provided for this review (no `evidence/` folder in the kitchen).
- Proof checked by reading: `feedback-model-mapping-tests.cs:60-81` (nullable converted item id, Version
  not a concurrency token, single FK to FeedbackItem with Cascade); `feedback-attachment-submit-tests.cs:40-46`
  (wrong owner rejected through `TryLinkAsync`); `feedback-attachment-tests.cs` `Link_Should_RejectAnEmptyItemId`.
- No targeted command was run. Build, test and audit results are the implementer's recorded `## Results`.
