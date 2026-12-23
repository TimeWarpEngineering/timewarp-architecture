# Cap compiler-loaded Roslyn packages at the SDK compiler

## Description

Architecture supports .NET SDK 11.0.101, whose compiler loads Roslyn assemblies up to 5.12.0. Task 632 reverted the incompatible Roslyn 5.13 compiler-loaded package bumps. Record the ceiling so the dependency selector respects the supported SDK.

## Requirements

- Under [ganda.audit] in .editorconfig, add exact package-pin-currency.ceiling rules Microsoft.CodeAnalysis.CSharp=sdk-roslyn and Microsoft.CodeAnalysis.CSharp.CodeStyle=sdk-roslyn. Explain why these run in the compiler host and cite task 659. Preserve any existing rules.
- Verify CSharp.Workspaces and Workspaces.MSBuild 5.13 compatibility independently on actual Architecture consumer graphs with their existing direct pins. Record any restore conflicts and affected projects. Keep Workspaces policy unchanged in this task.
- Verify the ceiling-aware selector defers incompatible releases for both IDs. Run the applicable build and tests. Preserve changes required by ganda repo audit --fix and record validation in work.md.
- Keep unrelated pins and version policy out of the change. Do not cut a release.

## Checklist

- [x] Add and verify both exact SDK ceilings.
- [x] Check Workspaces 5.13 against actual project graphs and record results.
- [x] Run validation and record results.

## Session

- Created: 01a29ce8-2c45-7f13-b34a-5974f11b22ff (2026-12-23)

## Notes

[Additional context]
