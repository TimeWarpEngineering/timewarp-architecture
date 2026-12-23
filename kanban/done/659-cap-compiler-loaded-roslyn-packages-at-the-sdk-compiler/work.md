## Session

2026-12-23 · Task 659 implementation
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-23T05:11:16Z
- Review oracle round 1: general reviewer (Claude Code, vendor anthropic, model claude-opus-5-6), 2026-12-23
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3a0c3b64-1b19-40e6-a2c6-9e58ea222f47, max-turns 80, artifacts verdict.json — 2026-12-23T05:12:51Z

## Goal (implementer restatement)

Architecture supports .NET SDK 11.0.101, whose compiler loads Roslyn assemblies up to 5.12.0. Task 632 reverted the incompatible Roslyn 5.13 compiler-loaded package bumps. Record the ceiling so the dependency selector respects the supported SDK.
- Under [ganda.audit] in .editorconfig, add exact package-pin-currency.ceiling rules Microsoft.CodeAnalysis.CSharp=sdk-roslyn and Microsoft.CodeAnalysis.CSharp.CodeStyle=sdk-roslyn. Explain why these run in the compiler host and cite task 659. Preserve any existing rules.
- Verify CSharp.Workspaces and Workspaces.MSBuild 5.13 compatibility independently on actual Architecture consumer graphs with their existing direct pins. Record any restore conflicts and affected projects. Keep Workspaces policy unchanged in this task.
- Verify the ceiling-aware selector defers incompatible releases for both IDs. Run the applicable build and tests. Preserve changes required by ganda repo audit --fix and record validation in work.md.
- Keep unrelated pins and version policy out of the change. Do not cut a release.
- Add and verify both exact SDK ceilings.
- Check Workspaces 5.13 against actual project graphs and record results.
- Run validation and record results.

## Independent Workspaces restore probes

With SDK 11.0.101, copy Directory.Packages.props beside the original and change only the named PackageVersion to 5.13.0. Run `dotnet restore <project> -p:DirectoryPackagesPropsPath=<absolute-copy-path> --force` for each direct consumer. Start each probe from the original pins and keep every project reference and direct package reference intact. The temporary copy was removed before the normal build.

- Microsoft.CodeAnalysis.CSharp.Workspaces 5.13.0 restored in timewarp-architecture-analyzers-tests and timewarp-architecture-sourcegenerator-tests. Both assets files resolved 5.13.0. web-infrastructure and web-server failed with NU1608 because Workspaces.MSBuild 5.12.0 requires Workspaces.Common exactly 5.12.0 and NuGet resolved 5.13.0.
- Microsoft.CodeAnalysis.Workspaces.MSBuild 5.13.0 failed in web-infrastructure and web-server with NU1107. Its exact Workspaces.Common 5.13.0 requirement conflicts with CSharp.Workspaces 5.12.0 requiring exactly 5.12.0. architecture-conformance-tests failed with NU1608 because CSharp.Workspaces and CSharp 5.12.0 require exact 5.12.0 dependencies while NuGet resolved Common and Workspaces.Common 5.13.0.

## Results

Set SDK-derived ceilings for Microsoft.CodeAnalysis.CSharp and Microsoft.CodeAnalysis.CSharp.CodeStyle so dependency updates stay compatible with the compiler that loads the analyzers and generators. Independent Workspaces upgrades conflict with existing dependencies in the web projects. Workspaces policy remains unchanged.

### Review disposition

Round 1, effort 1, roster general, reviewed at af1854574. Findings: 0 bug, 0 suggestion, 0 nit. Disposition: clean. The goal restatement matches the task. Records: `review/review-framework.md` and `review/round-1/`.

### How to validate

- Smoke with `ganda nuget outdated --package 'Microsoft.CodeAnalysis.CSharp*' --update --dry-run --no-cache`. Expect both exact IDs to select 5.12.0 and defer incompatible 5.13.0 on SDK 11.0.101. Both passed. CSharp.Workspaces remained eligible for 5.13.0.
- Repeat the independent restores above. Expect the project-specific conflicts recorded there.
- `./bin/dev build` passed with 0 errors and 0 warnings. No production code or test files changed and no repository tests reference the Ganda selector settings.
- `ganda repo audit --fix` passed all 46 checks with no warnings or changes.

## Review

- Round 1: Done
