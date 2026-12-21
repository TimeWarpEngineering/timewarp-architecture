# Read dev.jsonc from the canonical path in the template pack and dev-cli test

## Description

Task 643 (the `tools-timewarp-paths` repo-change wave, Flow 273) parked at implement. Two places read Architecture's own legacy `.timewarp/dev.jsonc`, and the migration specification (Flow 272, "Allowed updates") stops the move until code that reads a legacy path changes in its own change, first:

- `timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj:48`: `<Content Include="..\..\..\.timewarp\dev.jsonc" PackagePath="content\templates\TimeWarp.Architecture\.tools\timewarp\dev-cli\%(FileName)%(Extension)" />`.
- `tests/tools/dev-cli-tests/workflow-path-classes-tests.cs:212`: `RepoBuildConfig_Should_SkipSkillPathsAndBuildTheSetupAction` opens `Path.Combine(RepoRoot(), ".timewarp", "dev.jsonc")`.

Make both read `.tools/timewarp/dev-cli/dev.jsonc` when it exists and fall back to `.timewarp/dev.jsonc`, so they work before and after task 643 moves the file. Task 643 then moves the file with no code change, and a later cleanup may drop the fallback.

## Checklist

- [x] Pack the canonical file when it exists, else the legacy file, at the same package path (for example two `Content` items with `Condition="Exists(...)"`). Verify the packed template holds exactly one `.tools/timewarp/dev-cli/dev.jsonc` and no `.timewarp/dev.jsonc`, with the repository's current file.
- [x] Make the test read the canonical path when it exists, else the legacy path. Run it against the current tree.
- [x] Check that the template smoke run and the other `workflow-path-classes` tests still pass. Change no `dev.jsonc` entry and move no file; the move is task 643's.
- [ ] After this merges, resume task 643 (`ganda task work 643`) and tell Flow 273 that it can continue.

## Notes

The ADR-0015 precedence is canonical first, then legacy. Comments that name the legacy path stay as they are for task 643's move commit. Flow 273's wave run is `20261221T084151Z-3bfd38`.

## Session

- Created: 2455149 (2026-12-21), filed from Flow 273.
