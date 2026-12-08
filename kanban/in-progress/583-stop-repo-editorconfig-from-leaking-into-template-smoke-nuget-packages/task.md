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

## Goal (implementer restatement)

Template smoke restores NuGet packages into `artifacts/template-smoke/nuget-packages`, which sits
inside the monorepo, so Roslyn applies the monorepo root `.editorconfig` to package `contentFiles`
(for example `TimeWarp.Nuru.DevCli` sources) and their analyzer warnings fail the generated dev CLI.
Put a `root = true` `.editorconfig` at the smoke root (and at the publish-smoke root) so the walk
stops there, without moving the packages folder or relaxing analyzer rules on repo code.

Acceptance:
- `artifacts/template-smoke/.editorconfig` (`root = true`) is written when the smoke prepares its
  package folder; `artifacts/template-publish-smoke/.editorconfig` likewise after its dirs are reset.
- The packages folder path, the CI cache step, and `tools/dev-cli/Directory.Build.props` are unchanged.
- Unit tests in `template-smoke-package-cache-tests.cs` prove the file is created with `root = true`
  and that a second write leaves the same content.
- `./bin/dev build` passes and the package-cache test class passes.

## Checklist

- [x] Add helper in `TemplateSmokePackageCache` (or `TemplateSmokeRunner`) to write `root = true` `.editorconfig` in `SmokeRoot`
- [x] Apply the same `.editorconfig` boundary in `template-publish-smoke-command.cs`
- [x] Add unit test in `tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs`
- [x] Verify `./bin/dev build`, `./bin/dev test --project dev-cli-tests`, and `./bin/dev template-smoke`

## Session

- Created: 2224662 (2026-12-08)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 3e9b3a37-12e9-4582-b0b9-2da5414c12e6, max-turns 500, Done — 2026-12-08T11:37:55Z
- Review oracle: reviewed by Antigravity (effort 1, roster: general), session 8e1ea88d-a2b5-4f44-a07a-6059bd084c32, disposition clean (1 round, 0 findings) — 2026-12-08
- Review oracle: review by reviewer-antigravity-neon (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 80), artifacts general.md, merged.md, disposition.md — 2026-12-08T11:41:39Z

## Results

`dev template-smoke` and `dev template-publish-smoke` now write a `root = true` `.editorconfig` at
their smoke root (`artifacts/template-smoke/` and `artifacts/template-publish-smoke/`). Packages
restored into the run's `nuget-packages/` folder sit inside the monorepo, so Roslyn walked up from
their `contentFiles` (for example `TimeWarp.Nuru.DevCli` sources) to the repo root `.editorconfig`.
That file's id-level severities, such as `SYSLIB1045`, failed the generated `tools/dev-cli/dev.cs`.
The new `TemplateSmokePackageCache.WriteEditorConfigBoundary` stops that walk at the smoke root. The
packages folder path, the CI cache step, and `tools/dev-cli/Directory.Build.props` are unchanged.
Two unit tests cover the file being written with `root = true`, and a rerun leaving the same content.

### Review disposition

- **Rounds / roster:** 1 round, effort 1 (`general`)
- **Final counts:** 0 bug, 0 suggestion, 0 nit (0 open, 0 fixed, 0 wontfix)
- **Disposition:** `clean`
- **Artifacts:** `review/review-framework.md`, `review/round-1/merged.md`, `review/disposition.md`

### How to validate

Gates (run on this head):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test --project dev-cli-tests --filter-class WriteEditorConfigBoundary`
  (`tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs`; a csproj test file, not a
  standalone runfile): PASS, 2/2. `--filter-class Given_` (covers the file's other package-cache classes): PASS.
- `./bin/dev template-smoke` (after `self-install`): SUCCEEDED. `artifacts/template-smoke/.editorconfig` holds `root = true`.
- Repro of the CI failure: from `artifacts/template-smoke/work/SmokeDefault`, with
  `NUGET_PACKAGES=artifacts/template-smoke/nuget-packages` and no fallback, ran
  `dotnet run --no-cache tools/dev-cli/dev.cs -- --capabilities`. It restored `timewarp.nuru.devcli`
  into the run folder. Without the boundary file: exit 1, with `SYSLIB1045` in package content. With it: exit 0.

Smoke: run `./bin/dev template-smoke`.
Expect: `Template smoke SUCCEEDED`, plus `artifacts/template-smoke/.editorconfig` containing `root = true`.
For the CI case, repeat the repro above with the user cache cleared of `timewarp.nuru.devcli`.
Expect: the generated dev CLI compiles with no `SYSLIB1045`.

## Review

- Round 1: Done

## Notes

- Key files:
  - `tools/dev-cli/services/template-smoke/template-smoke-runner.cs`
  - `tools/dev-cli/services/template-smoke/template-smoke-package-cache.cs`
  - `tools/dev-cli/endpoints/template-publish-smoke-command.cs`
  - `tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs`
  - `tools/Directory.Build.props` (context on `ExemptPackageContentFromAnalyzers`)
- Companion follow-up filed in `timewarp-nuru` task 618 to convert `NupkgLayoutCheck.TfmSegmentRegex` to `[GeneratedRegex]`.
