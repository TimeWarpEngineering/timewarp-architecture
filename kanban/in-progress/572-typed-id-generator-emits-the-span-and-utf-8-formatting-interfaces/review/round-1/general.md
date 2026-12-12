# Round 1 — general
**Date:** 2026-12-12
**Scope reviewed:** branch `task/572-typed-id-generator-emits-the-span-and-utf-8` vs `master`: `typed-id-emitter.cs`, `typed-id-source-generator.cs`, `typed-id-source-generator-tests.cs`, version bump (`source/Directory.Build.props`, `timewarp-templates/Directory.Build.props`, `Directory.Packages.props`), and `task.md` `## Results`.

## Summary

The emitter adds `IFormattable`, `ISpanFormattable`, and `IUtf8SpanFormattable` to every generated
`[TypedId]` struct. Each member passes through to `Guid`: `ToString(format, provider)`, and two
`TryFormat` overloads that call Guid's public `TryFormat(destination, out written, format)`.
`IUtf8SpanParsable<T>` is also emitted, because `Guid` implements it on the pinned SDK 11.0.101.
Its `Parse`/`TryParse` keep the existing rule that `Guid.Empty` is rejected. `ToString()`, JSON,
`TypeConverter`, and EF are unchanged. Generated code stays BCL-only: it uses only `System` types
already imported. Both Design regions say which interfaces are emitted and why. The version bump
to `2.0.0-beta.38` is consistent across the three props files, and master is still on beta.37.
A new runtime test checks char-span, UTF-8 span, and interpolation output against `ToString()`,
including `default(TId)`.

The goal restatement matches the task. The one addition, `IUtf8SpanParsable<T>`, is the
conditional branch the task's Notes asked for, and `## Results` records it. Risk is low. The only
gap is that the new UTF-8 parse path has no assertion of its fail-closed empty-Guid rule.

## Issues

### Issue 1 — Severity: suggestion
- File: tests/analyzers/timewarp-architecture-sourcegenerator-tests/typed-id-source-generator-tests.cs:267
- Description: The change adds a public parse entry point, `IUtf8SpanParsable<T>` with
  `Parse(ReadOnlySpan<byte>, …)` and `TryParse(ReadOnlySpan<byte>, …)`
  (`typed-id-emitter.cs:189-207`). Its guard against `Guid.Empty` is a hand copy of the string and
  char-span guards, and that guard is the house "fail-closed on empty" rule
  (`principal-id.cs:7`, `profile-id-domain.cs:7`). The only test coverage is
  `ShouldContain("IUtf8SpanParsable<OrderId>")`. Nothing checks that UTF-8 `TryParse` of the empty
  Guid returns false, that UTF-8 `Parse` of it throws `FormatException`, or that a UTF-8
  round-trip (`TryFormat` to bytes, then `TryParse`) gives the same id. If a later edit drops
  `&& g != Guid.Empty` from this copy, an empty id gets in through UTF-8 input and no test fails.
  The runtime probe from this change already has the setup these checks need.
- Suggestion: In `Should_TryFormat_Char_And_Utf8_And_Interpolation_Match_ToString` (or a sibling
  test that uses the same probe and load context), add probe methods that (a) UTF-8 `TryParse` the
  bytes of `Guid.Empty.ToString()` and expect `false`, (b) UTF-8 `Parse` of the same bytes and
  expect a `FormatException`, and (c) round-trip a `New()` id through UTF-8 `TryFormat` then
  `TryParse` and expect an equal id. Record the test run in `## Results`.
- Status: open
