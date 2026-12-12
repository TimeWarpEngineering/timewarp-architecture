# TypedId generator emits the span and UTF-8 formatting interfaces

## Goal (implementer restatement)

A `[TypedId]` id already parses from a string and from a char span (`IParsable<T>`,
`ISpanParsable<T>`), but it formats only through `ToString()`. That forces a string allocation
before the value can go into a span, an interpolated string handler, or a UTF-8 buffer.

Acceptance:

- Every generated id implements `IFormattable`, `ISpanFormattable`, and `IUtf8SpanFormattable`,
  each member passing through to the same member on the underlying `Guid`. No `[TypedId]` option;
  every id gets this shape. Generated code stays BCL-only.
- `ToString()` stays `Value.ToString()`. JSON, `TypeConverter`, route form, and EF converters do
  not change. `default(TId)` still formats as the empty Guid.
- `IUtf8SpanParsable<T>` is added only if `Guid` implements it on the SDK in `global.json`.
- Tests: `TryFormat` to a char span and to a UTF-8 span match `ToString()`, and `$"{id}"` works.
- Design region on `typed-id-source-generator.cs` names the interfaces and why.
- Review round 1 M1 (fix pass): the UTF-8 parse surface gets runtime tests too. UTF-8 `TryParse` of
  the empty Guid returns false, UTF-8 `Parse` of it throws `FormatException`, and a `New()` id
  formatted to UTF-8 parses back equal.
- `./bin/dev build` is 0 warnings; the typed-id generator tests pass. Version and pins bump if
  `dev check-version` says the generator package version is already released.

## Description

A `[TypedId]` id formats only through `ToString()`. It parses through `IParsable<T>` and
`ISpanParsable<T>`, so the parse side has span support and the format side does not.

Andrew Lock's StronglyTypedId built-in Guid template also implements `IFormattable`,
`ISpanFormattable` and `IUtf8SpanFormattable`
(https://andrewlock.net/updates-to-the-stronglytypedid-library/). With those, an id can be
written into a span, an interpolated string handler, or a UTF-8 buffer without allocating a
string first.

No code in this repo needs that today. This task records the difference so it is not found
again later.

## Requirements

- The generated id implements `IFormattable`, `ISpanFormattable` and `IUtf8SpanFormattable`.
  Each member passes through to the same member on the underlying `Guid`.
- `ToString()` output does not change. The JSON form, the `TypeConverter`, the route form and
  the EF converters do not change.
- No new option on `[TypedId]`. Every id gets the same shape.
- The generated code still uses only the base class library, so an id still compiles in a
  contracts project and in the Blazor WebAssembly SPA.
- `default(TId)` formats as the empty Guid, as `ToString()` does today.
- The generator's Design region says which interfaces are emitted and why
  (`source/analyzers/timewarp-architecture-analyzers/generators/typed-id-source-generator.cs`).

## Checklist

- [x] `typed-id-emitter.cs` emits the three interfaces
- [x] Tests in `tests/analyzers/timewarp-architecture-sourcegenerator-tests/typed-id-source-generator-tests.cs`:
      `TryFormat` to a char span and to a UTF-8 span give the same text as `ToString()`, and an
      id works in an interpolated string
- [x] Design region updated
- [x] `dev build`, `dev check-version` (the generators ship as a package: version and pins).
      `dev template-smoke` and `ganda repo audit` stay with later host/CI nodes.

## Session

- Created: ab81c5d3-52a2-4eb4-a562-0fb64ba2a280 (2026-12-06)
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session 9d91dd0b-ee82-4c95-98c2-5c5a9656705e, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T00:59:03Z
- Review oracle round 1: general reviewer (claude, model claude-opus-5-5), effort 2, turn cap 120. Result: 1 open suggestion (M1, no UTF-8 parse empty-Guid or round-trip test). Fix pass requested. See `review/round-1/merged.md`. 2026-12-12
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 54452db9-7f02-47ad-96b6-0ed3b3570220, max-turns 120, artifacts general.md, merged.md — 2026-12-12T01:00:25Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6e6679af-10fd-4636-98b5-457a2563b178, max-turns 500, Done — 2026-12-12T01:04:08Z
- Implement oracle: audit-fix by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6), package-pin-currency — TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.15

## Review

- Round 1: Blocked — open M1
- Fix pass for round 1 (implementer-claude, model claude-opus-5-5): M1 fixed. The runtime probe test
  checks UTF-8 `TryParse`/`Parse` reject the empty Guid and a UTF-8 format-then-parse round-trip. 2026-12-12
- Round 2 (general reviewer, claude-opus-5-5, effort 1, turn cap 80): M1 verified fixed, no new
  findings. Disposition: clean. See `review/round-2/merged.md` and `review/disposition.md`. 2026-12-12
- Round 2: Done
## Notes

- Out of scope: ids backed by `int`, `long` or `string`, and per-id templates. Both are in the
  same post and neither is wanted now.
- `IUtf8SpanParsable<T>` is the matching parse interface. Add it only if `Guid` implements it
  on the SDK pinned in `global.json`; say which way it went in `## Results`.
- Found while comparing our generator with that post during task 571.

## Results

Generated `[TypedId]` structs now implement `IFormattable`, `ISpanFormattable`, and
`IUtf8SpanFormattable`, each member passing through to `Guid`, so an id can be written into a
span, an interpolated string, or a UTF-8 buffer without allocating a string first. `ToString()`,
JSON, `TypeConverter`, routes, and EF converters are unchanged. `Guid` implements
`IUtf8SpanParsable<Guid>` on SDK 11.0.101, so the matching UTF-8 parse interface is emitted too
(empty Guid still fails parse, and a runtime test proves it). Package version and pins are
`2.0.0-beta.38`. Host audit then failed `package-pin-currency` on `TimeWarp.Amuru.Tools`
`3.0.0-beta.14` (nuget.org had `3.0.0-beta.15`); that pin and `TimeWarp.Amuru` moved together
because Tools 3.0.0-beta.15 depends on Amuru >= 3.0.0-beta.15.

### How to validate

Smoke: `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/typed-id-source-generator-tests.cs`
Expect: pass, including `Should_TryFormat_Char_And_Utf8_And_Interpolation_Match_ToString` (`TryFormat` to a char span and to a UTF-8 span, and `$"{id}"`, match `ToString()`; `default(TId)` matches `Guid.Empty.ToString()`; UTF-8 `TryParse` of the empty Guid returns false, UTF-8 `Parse` of it throws `FormatException`, and a `New()` id round-trips through UTF-8 format and parse).

Smoke: `./bin/dev build`
Expect: 0 errors, 0 warnings.

Smoke: `./bin/dev test tests/tools/dev-cli-tests/git-new-repo-tests.cs`
Expect: pass (`GitNewRepo_.InitAsync_Given_`). Covers `TimeWarp.Amuru` after the pin bump.

That typed-id test file is not a standalone runfile (no `#if !JARIBU_MULTI` guard); `./bin/dev test <file>` ran the project filtered to `TypedIdSourceGenerator_Tests`. `git-new-repo-tests.cs` is the same (no `#if !JARIBU_MULTI` guard); `./bin/dev test <file>` ran the project filtered to `GitNewRepo_.InitAsync_Given_`. `tests/tools/architecture-start-sandbox/architecture-start-sandbox-tests.cs` references `TimeWarp.Amuru.Tools` but is a multi-hour sandbox; CI runs it.

Gates:

- `./bin/dev build`: PASS 0 Error(s), 0 Warning(s) in 106.1s
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/typed-id-source-generator-tests.cs`: PASS 12 succeeded, 0 failed (`TypedIdSourceGenerator_Tests`)
- Fix pass (review round 1 M1), tree with the UTF-8 parse checks:
  - `./bin/dev build`: PASS 0 Error(s), 0 Warning(s) in 146.1s
  - `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/typed-id-source-generator-tests.cs`: PASS 12 succeeded, 0 failed (`TypedIdSourceGenerator_Tests`)
- `./bin/dev check-version`: PASS, source `2.0.0-beta.38` is 1 prerelease increment ahead of published `2.0.0-beta.37`
- `./bin/dev deps check`: not in this repo's `./bin/dev --capabilities` (no package reference added; pins only)
- Audit fix (`package-pin-currency`, TimeWarp.Amuru and TimeWarp.Amuru.Tools 3.0.0-beta.15):
  - `./bin/dev build`: PASS 0 Error(s), 0 Warning(s) in 224.1s
  - `./bin/dev test tests/tools/dev-cli-tests/git-new-repo-tests.cs`: PASS 1 passed, 0 failed (`GitNewRepo_.InitAsync_Given_`)
  - `./bin/dev deps check`: not in this repo's `./bin/dev --capabilities` (pins only)

### Review disposition

- Rounds: 2. Roster: general (claude-opus-5-5). Effort 2 in round 1, effort 1 in round 2.
- Final counts: bug 0; suggestion 1 fixed (M1, UTF-8 parse empty-Guid and round-trip runtime test); nit 0. Open 0, wontfix 0.
- Disposition: **clean**.
- Artifacts: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

why: Steven 2026-12-06 "file a task for the formatting features, not needed yet but a task will capture it"
