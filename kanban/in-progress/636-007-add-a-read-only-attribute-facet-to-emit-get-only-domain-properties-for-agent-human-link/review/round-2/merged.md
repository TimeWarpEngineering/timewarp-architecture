# Round 2 — merged findings
**Date:** 2026-12-18
**Sources:** general
**Scope reviewed:** cd4a6f04f..f394c272a

## Summary

The round 1 fix is correct. The reader now refuses `«ReadOnly»` on an attribute omitted from the constructor, on a derived attribute, and on a `«ValueObject»` attribute, and a refusal test covers each case. The `GenerateProbe` refactor in the test file keeps every assertion. M1 is fixed. One new nit (M2) is outside this round's delta: the shipped aggregate skill does not list the facet. It is wontfix for this walk.

## Evidence

No screenshots were listed under evidence/ for this task, so none were viewed.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/analyzers/timewarp-architecture-analyzers/generators/domain-class-reader-storage.cs:128
- Description: In round 1, the reader accepted `«ReadOnly»` combined with `OmitFromConstructor`, on a derived attribute, or on a value-object attribute.
- Suggestion: Add a reader error and refusal tests.
- Source: general (round 1)
- Disposition notes: Fixed in 40cd20b6b. The rule at lines 128–132 adds a TWE021 error for all three combinations. The tests `ReadOnlyOmittedFromConstructor_Should_ReportTwe021`, `ReadOnlyDerivedAttribute_Should_ReportTwe021` and `ReadOnlyValueObjectAttribute_Should_ReportTwe021` (domain-model-source-generator-tests.cs:289–299) assert the diagnostic, the message, and that no sources are generated. `work.md` "Round 1 fix validation" records that they passed.

### M2 — Severity: nit — Status: wontfix
- File: skills/tw-aggregate-pattern/SKILL.md:212
- Description: The skill's Stereotypes bullet does not name the new `«ReadOnly»` stereotype. This gap was in the round 1 diff, not in the round 2 fix delta.
- Suggestion: Add `«ReadOnly»` to that bullet.
- Source: general
- Disposition notes: Wontfix for this walk, decided by the round 2 review oracle. The finding is outside the round 2 delta. The facet's rule already has a live home: the `ReadOnly` entry in the `domain-profile-model.cs` Design region. The skill names that file as the home of the profile types, and AGENTS.md allows a Design region as a rule's home. TWE021 refuses every misuse, so an author cannot apply the facet wrongly without noticing. A later change to that skill can add the one line.

## Duplicates / conflicts

- None (single reviewer).
