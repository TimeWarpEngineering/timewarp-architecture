# Round 1 — merged findings
**Date:** 2026-12-18
**Sources:** general
**Scope reviewed:** 659ed8690..4034d55a6

## Summary

FeedbackItem and FeedbackActivity structure now comes from `FeedbackItemsModel`. The generated
mapping matches the deleted hand-written one, behaviour is unchanged, and the recorded
pending-model, mapping, persistence and feedback tests cover the requirements. Two open
suggestions: fix the owned-key value generation in the emitter rather than in a hand-written
fix-up, and restore dropped Design intent.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: source/container-apps/web/features/feedback/feedback-item-value-generation-entity-type-configuration-infrastructure.cs:20
- Description: The generator emits the owned (owner id, `Sequence`) key without
  `ValueGeneratedNever()`, so EF/Npgsql infer an identity on `Sequence`. The port patches it in
  a second hand-written `IEntityTypeConfiguration<FeedbackItem>` instead of fixing the emitter,
  leaving the generated mapping wrong for any owned part with a one-member key.
- Suggestion: emit `.ValueGeneratedNever()` on owned key members in
  `entity-type-configuration-emitter.cs` (owned key emission, lines 131–160), document it in that
  Design region, regenerate the golden, and drop the `Sequence` line from the fix-up
  configuration; keep only the enum severity default there and narrow its Purpose and Design.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: source/container-apps/web/features/feedback/feedback-item-domain.cs:5
- Description: The Design-region rewrite drops intent the code does not show: `Unset` means
  "not reviewed" (including rows filed before severity existed); authorization for admin
  mutations is the endpoint's permission check and the aggregate guards only owner identity and
  non-empty principals; nothing deletes thread entries; assignee, tags, merging and kind
  re-classification are deferred.
- Suggestion: restore those statements without task numbers or dating (TWA0054).
- Source: general
- Disposition notes:

## Evidence

No screenshots were listed for this review; none viewed. Evidence is the diff, the generated
goldens under `goldens/domain-model/feedback-items/`, the emitter source, and the `## Results`
record in `work.md`. No commands were run beyond read-only git and `rg`.

## Duplicates / conflicts

- None.
