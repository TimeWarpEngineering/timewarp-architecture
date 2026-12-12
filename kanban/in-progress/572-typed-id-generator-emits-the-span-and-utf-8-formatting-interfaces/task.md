# TypedId generator emits the span and UTF-8 formatting interfaces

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

- [ ] `typed-id-emitter.cs` emits the three interfaces
- [ ] Tests in `tests/analyzers/timewarp-architecture-sourcegenerator-tests/typed-id-source-generator-tests.cs`:
      `TryFormat` to a char span and to a UTF-8 span give the same text as `ToString()`, and an
      id works in an interpolated string
- [ ] Design region updated
- [ ] `dev build`, `dev check-version` (the generators ship as a package: version and pins),
      `dev template-smoke`, `ganda repo audit`

## Session

- Created: ab81c5d3-52a2-4eb4-a562-0fb64ba2a280 (2026-12-06)

## Notes

- Out of scope: ids backed by `int`, `long` or `string`, and per-id templates. Both are in the
  same post and neither is wanted now.
- `IUtf8SpanParsable<T>` is the matching parse interface. Add it only if `Guid` implements it
  on the SDK pinned in `global.json`; say which way it went in `## Results`.
- Found while comparing our generator with that post during task 571.

why: Steven 2026-12-06 "file a task for the formatting features, not needed yet but a task will capture it"
