# Disposition — task 636-007

**Date:** 2026-12-18
**Outcome:** accepted-exceptions
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 raised one suggestion, M1: the reader accepted `«ReadOnly»` in combinations where it could not apply. The fix pass (40cd20b6b) added a TWE021 reader rule and three refusal tests, and round 2 confirmed M1 fixed. Round 2 raised one nit, M2: the shipped `tw-aggregate-pattern` Stereotypes bullet does not list `«ReadOnly»`. M2 is outside the round 2 delta, and the facet is already documented in the `domain-profile-model.cs` Design region, so it was marked wontfix.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M2 | nit | Outside the round 2 fix delta. The `domain-profile-model.cs` Design region documents the facet, the skill points to that file, and TWE021 refuses every misuse. A later skill edit can add the one-line mention. | review oracle (round 2) |

## Escalations

- None.
