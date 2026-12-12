# Round 2 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: tests/analyzers/timewarp-architecture-sourcegenerator-tests/typed-id-source-generator-tests.cs:299
- Description: (carried from round 1) The UTF-8 parse surface had no runtime test for the
  empty-Guid rejection or a UTF-8 format-then-parse round-trip.
- Source: general (round 1)
- Disposition notes: verified fixed in round 2. Commit 7dfc03a0f adds probe methods
  `Utf8TryParseEmpty`, `Utf8ParseEmpty`, and `Utf8RoundTrip`. The test asserts false,
  `FormatException`, and an equal round-trip through both `TryParse` and `Parse`. `## Results`
  records `dev build` 0 warnings and the targeted typed-id run (12 passed) on the fixed tree.

No new findings in round 2.

## Duplicates / conflicts

- None (single reviewer).

## Evidence

- No screenshots under `evidence/`. The delta is test code and kitchen only.
