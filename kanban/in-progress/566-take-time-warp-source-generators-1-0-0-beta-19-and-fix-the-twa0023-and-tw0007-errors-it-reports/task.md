# Take TimeWarp.SourceGenerators 1.0.0-beta.19 and fix the TWA0023 and TW0007 errors it reports

## Description

### Summary

`ganda repo audit` fails `package-pin-currency`: the dev-only `TimeWarp.SourceGenerators` pin in
`Directory.Packages.props` is 1.0.0-beta.18 and nuget.org has 1.0.0-beta.19 (published
2026-12-03). Moving the pin turns on rules that the codebase does not meet yet, so the build fails.
Until this task lands, `.editorconfig` `[ganda.audit]` holds the pin at beta.18
(`package-pin-currency.hold`, added by task 562-002).

### What 562-002 saw

`./bin/dev build` with the pin at beta.19 stopped in the first project it compiled,
`timewarp-architecture-convention-analyzers`, with 1528 TWA0023 errors and 74 TW0007 errors. Other
projects were not reached, so the full count is larger. Examples:

- TWA0023: `Identifier 'type' must end with type stem 'NamedTypeSymbol'` (126), `'invocation'` →
  `InvocationOperation` (54), `'type'` → `TypeSymbol` (50), `'context'` →
  `OperationAnalysisContext` (38), `'method'` → `MethodSymbol` (36).
- TW0007: `Move 'System.Collections.Generic' to 'global-usings.cs'` and the same for
  `System.Text.RegularExpressions` and `Microsoft.CodeAnalysis.Operations`.

### What

- Move the pin to 1.0.0-beta.19 (or the newest release then).
- Fix every diagnostic the new rules report, in every project, with no new suppression and no
  severity downgrade. If a rule looks wrong for a case, report it to timewarp-source-generators
  and stop rather than suppress it here.
- Remove the `package-pin-currency.hold` entry for TimeWarp.SourceGenerators from `.editorconfig`.

## Checklist

- [ ] Pin is the newest TimeWarp.SourceGenerators release
- [ ] `dev build` 0 warnings, 0 errors
- [ ] The `package-pin-currency.hold` entry is gone and `ganda repo audit` passes

## Session

- Created: 2759297 (2026-12-04), filed from task 562-002 when its audit failed on this pin

## Notes
