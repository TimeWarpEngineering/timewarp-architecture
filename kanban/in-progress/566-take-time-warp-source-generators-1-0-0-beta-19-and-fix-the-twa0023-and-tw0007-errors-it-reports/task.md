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

## Goal (implementer restatement)

Move the `TimeWarp.SourceGenerators` pin in `Directory.Packages.props` from 1.0.0-beta.18 to the
newest release on nuget.org (1.0.0-beta.19 on 2026-12-04), and make the whole tree build clean
under it: rename identifiers that TWA0023 flags so they end with their type stem, and move the
`using` directives TW0007 flags into each project's `global-usings.cs`. No new suppression, no
severity downgrade. If a rule is wrong for a case, report it upstream and stop.

Acceptance:

- The pin is the newest TimeWarp.SourceGenerators release.
- `./bin/dev build` finishes with 0 warnings and 0 errors.
- The `package-pin-currency.hold` line for TimeWarp.SourceGenerators is gone from `.editorconfig`
  and `ganda repo audit` passes.
- The suppression baseline does not rise.

## Checklist

- [ ] Pin is the newest TimeWarp.SourceGenerators release
- [ ] `dev build` 0 warnings, 0 errors
- [ ] The `package-pin-currency.hold` entry is gone and `ganda repo audit` passes

## Session

- Created: 2759297 (2026-12-04), filed from task 562-002 when its audit failed on this pin
- 2026-12-04 implement node: measured beta.19 across all projects (12,295 TWA0023, 3,306 TW0007, 118 TWA0055 sites); stopped as Blocked per the spec, see Notes. Pin and hold unchanged.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 39865276-7f11-43fe-8a91-952d540c5598, max-turns 500, Blocked — 2026-12-04T07:40:12Z

## Notes

### Blocked: three beta.19 rules are wrong for cases in this tree (2026-12-04, implement node)

The spec says: if a rule looks wrong for a case, report it to timewarp-source-generators and stop
rather than suppress it here. The implement node stopped. No product change is committed. The pin
and the `.editorconfig` hold are unchanged.

Method: the pin set to 1.0.0-beta.19 and the hold removed, then one exploratory
`dotnet build timewarp-architecture.slnx -p:TreatWarningsAsErrors=false` so every project compiles
and reports (`./bin/dev build` stops in the first project). Counts are unique file:line sites.

| Rule | Sites | Turned on by |
|------|-------|--------------|
| TWA0023 type-stem identifiers | 12,295 | beta.19 default (this repo had it off) |
| TW0007 global usings | 3,306 | beta.19 default (this repo had it off) |
| TWA0055 override calls base | 118 | new in beta.19 |

beta.19 release notes: "A package bump also turns these rules on." The spec's 1,600 count was only
the first project, `timewarp-architecture-convention-analyzers`.

Cases where the rule looks wrong:

1. **TWA0023 on wire and schema names.** It covers properties, so a fix renames serialized members.
   `get-role-contracts.cs(52)` `Guid RoleId` must end in `Guid`. `get-weather-forecasts-contracts.cs(47)`
   `DateTime Date` must end in `DateTime`. `superhero-dto-contracts.cs(25)` (gRPC) `DateTime BirthDate`.
   Renaming changes JSON names, `[ApiRoute]` route parameters, protobuf members, and EF column names.
   1,244 sites are PascalCase fields or properties.
2. **TWA0023 against tw-csharp.** The skill says type-stem naming does not apply to primitives and
   untyped boxes and rejects Hungarian (`titleString`). The analyzer does not skip `Guid` (489 sites),
   `DateTimeOffset` (174), `DateTime`, `OneOf` (258), or `JsonElement` (497). Its fix makes
   `tenantIdGuid`, `nowDateTimeOffset`, `resultOneOf`. The skill and the analyzer disagree. One of them
   changes upstream first.
3. **TWA0055 where the base throws or is not meant to be called.** `NavigationManager.NavigateToCore`
   (test navigation managers, `sign-in-state-tests.cs(486)`), FastEndpoints `EndpointWithoutRequest.HandleAsync`
   and `BaseEndpoint.Configure` (36 + 26 sites, `challenge-entra-endpoint-server.cs(99)`), and
   `ComponentBase.BuildRenderTree` in hand-written render components (`safe-markdown.cs(61)`).
   Calling base changes behavior or throws.
4. **TW0007 in standalone runfiles.** 2,262 of the 3,306 sites are under `tests/`. Many are Jaribu
   runfiles that `dotnet run --file` compiles alone. Moving their usings to a project
   `global-usings.cs` needs a check that the standalone run still sees them (or an
   `excluded_files` entry, which is a configuration choice for Steven, not this walk).

What unblocks this walk: a decision from Steven on cases 1 to 4. Either timewarp-source-generators
ships a release that skips them (value-like types and boxes for TWA0023, serialized members or an
opt-in for properties, known throwing bases for TWA0055), or Steven rules that this repo sets
`severity = none` for a rule (the spec forbids that without his say). After that, 12k+ renames need a
Roslyn rename tool, not hand edits; consider splitting the sweep per project.

## Blocked

2026-12-04: Needs Steven's decision on cases where beta.19 rules look wrong: either timewarp-source-generators ships a release that changes the rules, or Steven explicitly allows `severity = none` here. Cases: TWA0023 renames serialized contract/DTO/EF properties (wire names, routes, protobuf, columns) and forces names on Guid, DateTime(Offset), OneOf and JsonElement that tw-csharp rejects as Hungarian. TWA0055 flags overrides whose base throws or must not be called (NavigateToCore, FastEndpoints HandleAsync/Configure, BuildRenderTree). TW0007 flags 2,262 sites under tests/, many in standalone runfiles. Full counts and file:line examples are in the task 566 Notes.

## Parked

2026-12-04 at implement: Needs Steven's decision on cases where beta.19 rules look wrong: either timewarp-source-generators ships a release that changes the rules, or Steven explicitly allows `severity = none` here. Cases: TWA0023 renames serialized contract/DTO/EF properties (wire names, routes, protobuf, columns) and forces names on Guid, DateTime(Offset), OneOf and JsonElement that tw-csharp rejects as Hungarian. TWA0055 flags overrides whose base throws or must not be called (NavigateToCore, FastEndpoints HandleAsync/Configure, BuildRenderTree). TW0007 flags 2,262 sites under tests/, many in standalone runfiles. Full counts and file:line examples are in the task 566 Notes.

No failing command output.
