# Round 1 — general
**Date:** 2026-12-05
**Scope reviewed:** branch `task/564-template-smoke-uses-a-per-run-package-cache-so` vs merge-base `c0f886cd` (master), product diff and task.md Goal against the original requirements

## Summary

`dev template-smoke` packs as before, then points `NUGET_PACKAGES` at `artifacts/template-smoke/nuget-packages` and `NUGET_FALLBACK_PACKAGES` at the previous user cache. Restore, build, the generated dev CLI, and the test runs inherit that process environment. `dotnet new` also gets a per-run `DOTNET_CLI_HOME`. The run deletes `2.0.0-smoke` from the user cache at the start and from the run folder at the start and in `finally`. CI drops the evict step and caches both folders under the same key rule as setup-ci.

The implementer restatement matches the original task: per-run folder rather than a per-run version, nothing left in `~/.nuget/packages/*/2.0.0-smoke`, the evict step removed, and `--matrix` variants sharing one folder. The template hive is extra isolation for `dotnet new install`, recorded in Results, and it does not narrow the package-cache goal. Recorded results cover `./bin/dev build`, the new package-cache tests, the content-asset tests, and two smokes started together. No misread.

One suspected bug was checked and did not hold. `ExemptPackageContentFromAnalyzers` now cross-joins every compile path with `$(NuGetPackageRoot)` and `$(NuGetPackageFolders)`. A repo build stays green if that match is too wide, so the recorded build does not prove repo source is still analyzed. Targeted command: `dotnet msbuild /tmp/tw564-exempt-probe.proj /t:ProbeBoth /t:ProbeRootOnly /t:ProbeEmptyRoot` (a throwaway project with the same item logic, three compile paths, and the three folder shapes). Reason: the `StartsWith` filter might exempt every compile item, including when a folder entry is empty. Result: source `Program.cs` was not matched; only the two package-content paths were; an empty `NuGetPackageRoot` did not add an empty folder. No finding.

## Issues

None.
