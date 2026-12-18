# Round 2 — merged findings
**Date:** 2026-12-18
**Sources:** general
**Scope reviewed:** aab9483aa..73ecbf918

## Summary

Both round-1 findings are fixed in 2eb68d274, and the fix delta has no new findings.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-owned-activity-tests.cs:79
- Description: No test covered the unmarked owned-key branch.
- Source: general
- Disposition notes: Fixed in 2eb68d274. `UnmarkedKey_Should_IncludeOnlyRequiredStoredAttributes`
  asserts the exact `HasKey` line (owner id plus `Sequence`), the optional `Note` `Property` call, and
  the derived `Summary` `Ignore`. The test compiles with no diagnostics.

### M2 — Severity: nit — Status: fixed
- File: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:22
- Description: The Design regions in both emitters and in the profile model did not match the new behavior.
- Source: general
- Disposition notes: Fixed in 2eb68d274. Both emitter Design regions now describe EnumAsString
  conversion, derived `Ignore`, the default key, explicit owned `Property` calls, null-guarded
  optional string checks and `public partial` derived getters. The profile's «Column» sentence order is
  fixed. Each clause was checked against the emitter code.

## Duplicates / conflicts

- None; single reviewer.
