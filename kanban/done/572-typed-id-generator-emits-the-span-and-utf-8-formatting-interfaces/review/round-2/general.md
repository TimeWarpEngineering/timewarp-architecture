# Round 2 — general
**Date:** 2026-12-12
**Scope reviewed:** fix delta since round 1: commit 7dfc03a0f (`tests/analyzers/timewarp-architecture-sourcegenerator-tests/typed-id-source-generator-tests.cs`, `task.md`) and f61d536a4 (kitchen land only).

## Summary

The fix pass adds three probe methods to the runtime test's compiled probe: `Utf8TryParseEmpty`,
`Utf8ParseEmpty`, and `Utf8RoundTrip`. The test asserts that UTF-8 `TryParse` of the empty Guid's
bytes returns false, that UTF-8 `Parse` of them throws `FormatException` (unwrapped from the
reflection `TargetInvocationException`), and that a `New()` id formatted to UTF-8 parses back equal
through both `TryParse` and `Parse`. These checks exercise the emitted `g != Guid.Empty` guard in
`typed-id-emitter.cs` (UTF-8 `TryParse`) and the `Parse` path that throws through it, so dropping the
guard now fails the test. The test's Purpose region names the new checks. `## Results` and
`### How to validate` record a fresh `dev build` (0 warnings) and the targeted typed-id test run
(12 passed) on the fixed tree. Round 1 M1 is resolved. No new defects in the delta.

## Issues

<!-- None. -->

## Checked, no finding

- No product code changed in the delta; only the test file and kitchen. Generator output is the
  same as round 1.
- No assertion was loosened: the earlier format checks are unchanged, and the new checks only add.
- The round-trip probe also covers the `IUtf8SpanFormattable.TryFormat` output being parseable, not
  only matching `ToString()`.
- The test count stays at 12 because the checks extend the existing test method instead of adding one.
