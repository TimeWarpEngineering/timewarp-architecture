# Stop repo editorconfig from leaking into template-smoke nuget-packages

## Description

`template-smoke` fails in CI when compiling the generated app's `tools/dev-cli/dev.cs` (`dotnet run tools/dev-cli/dev.cs -- --capabilities`):

```text
artifacts/template-smoke/nuget-packages/timewarp.nuru.devcli/4.0.0-beta.21/content/any/services/nupkg-layout-check.cs(37,82): error SYSLIB1045: Use 'GeneratedRegexAttribute' to generate the regular expression implementation at compile-time.
```

Why this happens:
- `template-smoke` sets `NUGET_PACKAGES` to `artifacts/template-smoke/nuget-packages` (inside the monorepo directory tree) so the CI job can cache it (`.github/workflows/workflow.yml:474`).
- The generated app (`artifacts/template-smoke/work/SmokeDefault/`) gets its own `.editorconfig` with `root = true`, so files under `work/SmokeDefault/` stop walking there.
- `artifacts/template-smoke/nuget-packages/` is a sibling of `work/`, with no `.editorconfig` boundary above it. When a NuGet package with `contentFiles` (such as `TimeWarp.Nuru.DevCli` `4.0.0-beta.21`) is restored into `artifacts/template-smoke/nuget-packages/` instead of `~/.nuget/packages`, Roslyn walks up from `artifacts/template-smoke/nuget-packages/...` and picks up the monorepo root `.editorconfig`.
- Because directory `.editorconfig` files override `.globalconfig` (`ExemptPackageContentFromAnalyzers` in `tools/Directory.Build.props`) and id-level severities (`dotnet_diagnostic.SYSLIB1045.severity = warning` at `.editorconfig:361`) win over bulk `dotnet_analyzer_diagnostic.severity = none`, the monorepo's strict rules fail compilation of NuGet package content files under `TreatWarningsAsErrors`.

This broke PR #772 (task 581) on CI run `47991420870` even though task 581 did not touch `Directory.Packages.props` or `tools/dev-cli/`.

## Propagation

template-only

## Requirements

1. **Keep `artifacts/template-smoke/nuget-packages` at its existing path** so `.github/workflows/workflow.yml` (`actions/cache` on `artifacts/template-smoke/nuget-packages`) and `tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs` remain intact.
2. **Isolate the smoke root from the monorepo `.editorconfig`:**
   - Write a minimal `.editorconfig` containing `root = true` inside `SmokeRoot` (`artifacts/template-smoke/.editorconfig`) when preparing the smoke run folder in `tools/dev-cli/services/template-smoke/template-smoke-runner.cs` / `template-smoke-package-cache.cs` (so Roslyn stops walking above `artifacts/template-smoke/nuget-packages/`, matching how restores into `~/.nuget/packages` behave outside the repo).
   - Also write the same `root = true` `.editorconfig` under `artifacts/template-publish-smoke/` in `tools/dev-cli/endpoints/template-publish-smoke-command.cs` so publish smoke is equally insulated.
   - Do **not** add `SYSLIB1045` to `NoWarn` in `tools/dev-cli/Directory.Build.props` (keep repo-owned CLI code under full analyzer checks).
3. **Tests & verification:**
   - Add/update unit tests in `tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs` verifying the `root = true` `.editorconfig` boundary is created (and idempotent when re-run).
   - Run `./bin/dev build`, `./bin/dev test --project dev-cli-tests`, and `./bin/dev template-smoke` (confirming `SmokeDefault` builds and the generated `tools/dev-cli/dev.cs` runs cleanly even when `TimeWarp.Nuru.DevCli` is restored into `artifacts/template-smoke/nuget-packages/`).

## Checklist

- [ ] Add helper in `TemplateSmokePackageCache` (or `TemplateSmokeRunner`) to write `root = true` `.editorconfig` in `SmokeRoot`
- [ ] Apply the same `.editorconfig` boundary in `template-publish-smoke-command.cs`
- [ ] Add unit test in `tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs`
- [ ] Verify `./bin/dev build`, `./bin/dev test --project dev-cli-tests`, and `./bin/dev template-smoke`

## Session

- Created: 2224662 (2026-12-08)

## Notes

- Key files:
  - `tools/dev-cli/services/template-smoke/template-smoke-runner.cs`
  - `tools/dev-cli/services/template-smoke/template-smoke-package-cache.cs`
  - `tools/dev-cli/endpoints/template-publish-smoke-command.cs`
  - `tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs`
  - `tools/Directory.Build.props` (context on `ExemptPackageContentFromAnalyzers`)
- Companion follow-up filed in `timewarp-nuru` task 618 to convert `NupkgLayoutCheck.TfmSegmentRegex` to `[GeneratedRegex]`.
