# Round 1 — merged findings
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
- File: tests/analyzers/timewarp-architecture-sourcegenerator-tests/typed-id-source-generator-tests.cs:267
- Description: The change emits `IUtf8SpanParsable<T>`, a new public parse entry point
  (`typed-id-emitter.cs:189-207`). It has a hand-copied `Guid.Empty` guard, which enforces the
  house fail-closed-on-empty rule. The only test is a text `ShouldContain` on the interface name.
  No test checks that UTF-8 `TryParse` or `Parse` rejects the empty Guid, and none checks a UTF-8
  format-then-parse round-trip. If the guard is dropped, no test fails.
- Suggestion: Extend the runtime probe test (same compile, emit, and load context) with three
  checks. UTF-8 `TryParse` of the empty Guid's bytes returns false. UTF-8 `Parse` of them throws
  `FormatException`. A `New()` id formatted to UTF-8 and parsed back is equal to the original.
  Record the targeted test run in `## Results`.
- Source: general
- Disposition notes: fixed in the round-1 fix pass. `Should_TryFormat_Char_And_Utf8_And_Interpolation_Match_ToString`
  now asserts UTF-8 `TryParse` of the empty Guid is false, UTF-8 `Parse` of it throws `FormatException`,
  and a `New()` id round-trips through UTF-8 `TryFormat` then `TryParse`/`Parse`. Targeted run: 12 passed.

## Duplicates / conflicts

- None (single reviewer).

## Evidence

- No screenshots under `evidence/`. The change is generator and test code only.

## Checked, no finding

- Goal restatement vs task: it matches. Adding `IUtf8SpanParsable<T>` is the conditional the task's
  Notes asked for, and `## Results` records that it was added. No misread.
- `TryFormat` ignores `provider`: correct. Guid has no public provider overload, and Guid's own
  `ISpanFormattable` implementation ignores the provider too. The emitter's Design region records this.
- BCL-only: the generated file already imports `using System;`, and every new type is in `System`.
- `ToString()` is unchanged, and a test asserts it. JSON, `TypeConverter`, and EF emit code is untouched.
- Version: `2.0.0-beta.38` is in `source/Directory.Build.props`, in `timewarp-templates/Directory.Build.props`, and in every
  task-124 pin. Master is still on beta.37, so there is no bump collision. `check-version` PASS is recorded.
- Recorded gates: `## Results` lists `dev build` with 0 warnings, the targeted typed-id tests
  (12 passed), and `check-version`. That covers the change. No gate was re-run by this review.
