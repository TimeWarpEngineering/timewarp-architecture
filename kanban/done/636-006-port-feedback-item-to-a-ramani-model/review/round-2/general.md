# Round 2 — general
**Date:** 2026-12-18
**Scope reviewed:** 4034d55a6..601692de2 (fix commit `eed4328a1` plus kitchen lands `df114b0f3`, `601692de2`); re-verification of round-1 M1 and M2.

## Summary

The fix pass moves `ValueGeneratedNever()` for owned key members into
`EntityTypeConfigurationEmitter` and drops the `Sequence` line from the hand-written
value-generation configuration. That configuration now keeps only the typed severity default, and
its Purpose and Design are narrower to match. The emitter now writes a `Property` call for every
non-derived owned member. Before, it wrote one only when the member had facets or was optional or
non-key. In practice the only new output is a `Property(...).ValueGeneratedNever()` line for a key
member without facets (Widget `Quantity`, FeedbackActivity `Sequence`). Facet-carrying string keys
(Role `PermissionId` and `Scope`, Widget `Code` and `Label`) gain a trailing
`.ValueGeneratedNever()`. EF infers no value generation for string or composite non-owned key
parts, so that adds no schema change. The recorded `has-pending-model-changes` re-run on
`PostgresDbContext` agrees, and that context holds Roles and Feedback. The feedback Design region
now restates the intent round 1 found missing: what Unset means, the authorization boundary, that
nothing deletes thread entries, and the deferred features. It has no task numbers or dates. Risk is
low.

## Issues

None. Both round-1 findings are fixed:

- **M1 — fixed.** `entity-type-configuration-emitter.cs:134-162` (`IsOwnedKey` and the
  `ValueGeneratedNever` append), the emitter Design at lines 25-27, the regenerated goldens
  (`goldens/domain-model/feedback-items/…`, `goldens/domain-model/roles/…`, the Widget source-generator
  golden), new generator assertions in `domain-model-owned-activity-tests.cs` (explicit and inferred
  key), and `feedback-model-mapping-tests.cs:61`, which still asserts `ValueGenerated.Never` on
  `Sequence` now that the hand-written line is gone.
- **M2 — fixed.** `feedback-item-domain.cs:5-18` restores all four statements.

Recorded validation in `work.md` → `#### Round 1 fix validation` covers the regenerate, build,
generator and mapping tests, the pending-model check and the audit. No commands were run in this
review beyond read-only git and `rg`.
