# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** 659ed8690..4034d55a6 (product commit 86ad91dc6; base is the merge-base with master)

## Summary

The change moves FeedbackItem and FeedbackActivity structure onto `FeedbackItemsModel` and
deletes the hand-written EF configuration in favour of the generated one. The generated
golden matches the deleted mapping (tables, schema, owner key + `Sequence`, enum-as-string at
32, optional activity fields, `Version` property-access pin, private `FeedbackActivity`
constructor), the behaviour partials keep `File`, the named mutations, `Append` and
`Invariants` unchanged, and the recorded `has-pending-model-changes` run is clean. Two issues:
the generator does not reproduce `ValueGeneratedNever` on an owned key member, so the port
patches it with a second hand-written `IEntityTypeConfiguration<FeedbackItem>` instead of fixing
the emitter; and the Design-region rewrite drops intent that the code cannot show.

The implementer restatement copies the task; no misread.

Checked, not a finding: `FeedbackActivity` is now a `sealed record` (the «ValueObject»
emission). Its properties are get-only, so `with` can only clone, and the sealed record's copy
constructor is private, which the new reflection test asserts. Filing fields on `FeedbackItem`
moved from get-only to `private set`; that is the emitter's fixed shape for every aggregate
root (`domain-model-emitter.cs:144`), not this port's choice. Index rationale removed with the
old configuration's Design region still lives in `ef-feedback-store-infrastructure.cs:17`.
`Version` concurrency and the private constructor are both covered by recorded tests
(`feedback-model-mapping-tests.cs`, `feedback-items-model-definition-tests.cs`).

## Issues

### Issue 1 — Severity: suggestion
- File: source/container-apps/web/features/feedback/feedback-item-value-generation-entity-type-configuration-infrastructure.cs:20
- Description: The generated owned mapping keys `FeedbackActivity` on (owner id, `Sequence`) but
  emits no `ValueGeneratedNever()` for `Sequence`. EF's owned-collection convention then marks the
  single non-FK key member `OnAdd`, and Npgsql turns that into an identity column; the implementer
  hit exactly this drift. The port fixes it with a second hand-written configuration for the same
  entity, so the generated mapping is still wrong for this model and for the next model whose
  owned part has a one-member key (an int becomes identity, a Guid gets a client-side generator).
  Owned value-object keys are always application-assigned (the part has no identity of its own),
  so the emitter can state this unconditionally. "When two things must agree, generate one from
  the other": the fix-up file is a second source for the generated mapping.
- Suggestion: in `source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs`
  (owned key emission near line 131–160) emit `.ValueGeneratedNever()` on every owned key member,
  say so in that file's Design region, regenerate the golden, and delete the `Sequence` line from
  the fix-up configuration. The enum `HasDefaultValue(Unset)` can stay hand-written (the profile
  only carries a boolean or SQL default); keep the file for that and narrow its Purpose and Design
  to the default alone. The existing `ValueGenerated.Never` assertion in
  `feedback-model-mapping-tests.cs` keeps proving the result.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/container-apps/web/features/feedback/feedback-item-domain.cs:5
- Description: The task asked to reconcile the Design region with the model, removing task
  numbers. The rewrite also drops intent that the code does not show and that no other file
  carries: severity `Unset` means "not reviewed", including rows filed before severity existed;
  who may call the admin mutations is the endpoint's permission check, and the aggregate only
  guards what it can know (owner identity for filer replies, non-empty principals); nothing
  deletes thread entries; assignee, tags, merging and kind re-classification are deferred.
  Under the evidence policy a Design region is the record of intent, so these losses are not
  reconciliation.
- Suggestion: restore those four statements in the Design region of
  `feedback-item-domain.cs`, without task numbers or since/until dating (TWA0054). Keep the new
  model-facing sentences.
- Status: open
