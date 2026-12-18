# Round 2 — general
**Date:** 2026-12-18
**Scope reviewed:** cd4a6f04f..f394c272a (the round 1 fix delta: commit 40cd20b6b and the kitchen landing f394c272a)

## Summary

The fix adds one reader rule in `domain-class-reader-storage.cs`. When `«ReadOnly»` is combined with `Column(OmitFromConstructor: true)`, a derived attribute, or a `«ValueObject»` attribute, the reader adds a TWE021 error: "needs a stored entity attribute included in the constructor for «ReadOnly»". The `IsReadOnly` value passed to `DomainAttribute` is now the same local the rule checks. Three `ShouldRefuse` tests cover the three combinations. `ShouldRefuse` asserts a single TWE021 diagnostic, the message text, and no generated sources, so each test fails if the rule is removed. The test file also moves the repeated run-and-assert setup into a `GenerateProbe` helper. That is a pure refactor, and the recorded Results say it was done to clear TWA0038. No assertion was loosened. `work.md` records the build, the generator test file run (all groups passed), and the audit for this fix. Round 1 M1 is fixed.

One new nit, outside this round's delta: the shipped `tw-aggregate-pattern` skill's stereotype list does not name `«ReadOnly»`.

## Issues

### Issue 1 — Severity: nit
- File: skills/tw-aggregate-pattern/SKILL.md:212
- Description: The **Stereotypes** bullet lists the domain profile's stereotypes and the facets of «Column». The new `«ReadOnly»` stereotype is not on it, and the word appears nowhere else in the skill. An agent in a generated app that reads the skill will not find the facet unless it opens `domain-profile-model.cs`. The bullet does point there, and the facet's Design region in that file describes it. This gap was in the round 1 diff too. It is not in the round 2 fix delta.
- Suggestion: Add `«ReadOnly»` (a stored entity attribute assigned only in the constructor; it emits `{ get; }`) to the Stereotypes bullet.
- Status: open
