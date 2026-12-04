# Take TimeWarp.SourceGenerators 1.0.0-beta.19 and fix the TWA0023 and TW0007 errors it reports

## Description

### Summary

Take the TimeWarp.SourceGenerators release that contains timewarp-source-generators task 051
(newer than 1.0.0-beta.19). Remove the `.editorconfig` `package-pin-currency.hold` for it. Make the
tree meet TWA0023, TW0007 and TWA0055 with all three on, with no severity downgrade.

`ganda repo audit` fails `package-pin-currency` while the pin sits at beta.18. Task 562-002 added the
hold. The first walk of this task measured beta.19 and stopped, because three rules were wrong for
some cases. Steven ruled on those cases. The measurements are in Notes.

### Decisions (Steven 2026-12-04)

1. **TWA0023 applies to properties, including contract, DTO and entity members.** This template owns
   both sides of every wire name, route parameter, protobuf member and column, and has no production
   data, so renaming them is fine. Two words for one concept is the fault the rule catches:
   `PrincipalId OwnerId` becomes `PrincipalId` or `OwnerPrincipalId`. Pick the type's name. A DTO
   that mirrors a third-party format keeps its wire name with `[JsonPropertyName]`.
2. **TWA0023 skips types whose name says nothing about the role:** `Guid`, `DateTime`,
   `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, `JsonElement`, and `OneOf<...>`. This is an
   analyzer change, made upstream in timewarp-source-generators task 051. Nothing here works around
   it. Side note from Steven, not a requirement: ids should move to strongly typed ids over a plain
   `Guid`, and the rule then applies to them again.
3. **TWA0055 is right as built.** A base that throws or is an empty placeholder is exempted
   explicitly through `dotnet_diagnostic.TWA0055.exempt_methods` in `.editorconfig`, each with a
   reason. Known ones: FastEndpoints `HandleAsync` and `Configure` bases (throw),
   `Microsoft.AspNetCore.Components.NavigationManager.NavigateToCore` (throws),
   `Microsoft.AspNetCore.Components.ComponentBase.BuildRenderTree` (empty; Razor generated code never
   calls it). Every other site is examined: add the base call where the rule is right, add a list
   entry with a reason where the base throws or must not be called.
4. **TW0007 is right for project files.** A file that starts with a shebang is a runfile that compiles
   alone. Its usings stay in the file next to its `#:package` lines, and the analyzer skips it
   (upstream task 051). Files pulled into a runfile by an `#:include` line have no shebang. They are
   named in `dotnet_diagnostic.TW0007.excluded_files`, each with a reason.

## What

- Bump the pin in `Directory.Packages.props` to the release that contains source-generators task 051.
- Remove the `package-pin-currency.hold` lines in `.editorconfig`.
- Fix statements that become untrue: "TWA0023 warns and is disabled" in `Directory.Build.props`,
  "TW0007 is disabled by default" in `.editorconfig`, and the AGENTS.md diagnostics row if needed.
- **Re-measure first** with the new version. Record counts per rule in Notes. The old counts drop
  after the analyzer exemptions.
- **TWA0023.** Rename every reported identifier, properties on contracts, DTOs and entities
  included. Use a Roslyn rename tool (the roslynk skill, or a code fix with fix-all), not hand edits.
  Where a rename changes generated or checked-in output, regenerate it (`dev regenerate-generated`,
  EF migrations or snapshots when a column name changes, goldens). Keep the wire name with
  `[JsonPropertyName]` where a DTO mirrors a third-party format. Where two names existed for one
  concept, pick the type's name. Update skills (`tw-csharp`) if their examples or rule text disagree
  with the analyzer after the change.
- **TW0007.** Move file-level usings into each project's `global-usings.cs`. Shebang runfiles are
  skipped by the analyzer. Add the `#:include`d files that have no shebang to
  `dotnet_diagnostic.TW0007.excluded_files` with a reason (8 today, for example
  `feedback-triage-world-tests.cs`; find them from the `#:include` lines). Check whether
  `.githooks/Directory.Build.props` still needs to switch analyzers off once shebang files are
  skipped. If not, turn them back on. If it does, correct its comment.
- **TWA0055.** Add `dotnet_diagnostic.TWA0055.exempt_methods` to `.editorconfig` listing the four
  framework bases with a reason each. Examine every other reported site as in decision 3. Record the
  sorted exemption list in Notes.
- The diff is very large. The walk may split the work per project or per rule into child tasks under
  this parent, if that keeps each PR reviewable.

## Gates

- `dev build`: 0 warnings and 0 errors.
- The full test suite: `dev workflow --phase test --group fast` and the integration group, not only
  the build, because renames reach serialized names.
- `dev template-smoke --matrix`, because `#if` regions are touched.
- `dev lint-skills` if skills change.
- `ganda repo audit`.

## Depends on

- timewarp-source-generators 051 released (the package version that contains it is published)

## Goal (implementer restatement)

Move the `TimeWarp.SourceGenerators` pin to 1.0.0-beta.20, the first release that contains
timewarp-source-generators task 051 (value-like types and OneOf skipped by TWA0023, shebang
runfiles skipped by TW0007). Drop the `package-pin-currency.hold` for it. With TWA0023, TW0007
and TWA0055 all on at their package severity, the tree builds clean: identifiers TWA0023 reports
are renamed with a Roslyn tool so they end with their type stem (properties on contracts, DTOs and
entities included; a third-party wire shape keeps its name through `[JsonPropertyName]`); plain
file-level usings move to each project's `global-usings.cs`, and files pulled into runfiles by
`#:include` with no shebang go in `dotnet_diagnostic.TW0007.excluded_files` with a reason;
overrides either call base or have their base listed in `dotnet_diagnostic.TWA0055.exempt_methods`
with a reason. Statements that say these rules are off are corrected.

Acceptance:

- Pin is 1.0.0-beta.20 and the hold line is gone; `ganda repo audit` passes.
- `./bin/dev build` is 0 warnings and 0 errors with no new suppression or severity downgrade.
- Counts per rule after the bump, and the sorted TWA0055 exemption list, are in Notes.
- Renames that reach generated or checked-in output (goldens, migrations) are regenerated, and
  `tw-csharp` agrees with the analyzer.
- Tests touched by the change pass.

## Checklist

- [ ] Pin is the release that contains source-generators task 051
- [ ] Re-measured with the new version; counts per rule in Notes
- [ ] `package-pin-currency.hold` entry removed and `ganda repo audit` passes
- [ ] Stale statements fixed (`Directory.Build.props`, `.editorconfig`, AGENTS.md row)
- [ ] TWA0023: every site renamed with a Roslyn tool; generated outputs, migrations and goldens regenerated; `tw-csharp` agrees
- [ ] TW0007: usings moved to `global-usings.cs`; `#:include`d files listed in `excluded_files` with reasons; `.githooks/Directory.Build.props` checked
- [ ] TWA0055: `exempt_methods` has the four framework bases with reasons; every other site examined; sorted list in Notes
- [ ] `dev build` 0 warnings, 0 errors
- [ ] Full test suite green (fast and integration groups)
- [ ] `dev template-smoke --matrix`, `dev lint-skills` (if skills changed), `ganda repo audit` pass

## Session

- Created: 2759297 (2026-12-04), filed from task 562-002 when its audit failed on this pin
- 2026-12-04 implement node: measured beta.19 across all projects (12,295 TWA0023, 3,306 TW0007, 118 TWA0055 sites); stopped as Blocked per the spec, see Notes. Pin and hold unchanged.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 39865276-7f11-43fe-8a91-952d540c5598, max-turns 500, Blocked — 2026-12-04T07:40:12Z

## Notes

#

The first walk parked at implement on 2026-12-04 because of the cases above. Steven's decisions of 2026-12-04 resolve them.
