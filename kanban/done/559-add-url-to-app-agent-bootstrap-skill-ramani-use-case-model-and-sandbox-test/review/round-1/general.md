# Round 1 — general
**Date:** 2026-12-02
**Scope reviewed:** branch vs `master`, commit `970862aa6` (17 files, +1115/−8), plus the kitchen `## Results` and `### How to validate`.

## Summary

The change adds a `TimeWarp.Ramani.UseCases` model of the URL-to-app flow (one subject, 4 includes,
7 conditional extends, a use case → skill → sandbox scenario map, and a checked-in Pele diagram that
a test compares with `UseCaseDiagram.Emit`), a packed `tw-architecture-start` skill, a corrected
readme install section, and a clean-HOME sandbox runfile. The new test project sits under
`tests/tools/`, so `TestGroups` puts it in the `fast` group and CI runs it. Template exclusions,
the slnx `#if (false)` folder, and the template-smoke required-skill list are all updated. Facts in
the skill and readme check out against the repo: `global.json` 11.0.100 / `latestFeature`, all five
flags default `true`, `sourceName` `TimeWarp.Architecture`, the `appNameKebab` DNS-label transform,
`BrandOptions.ProductName` in web-server `appsettings.json`, `Git.FindRoot()` in the dev CLI, and the
`aspire setup` bundle note in `tw-deploy`. The recorded gates cover the change (build, the two
model/document test files, the sandbox runfile, `lint-skills`, audit). No bugs found. The themes are
drift gaps in the checks that are meant to keep the model, skill, and readme in agreement, and two
sandbox scenarios that are marked reached without exercising what their id names.

## Issues

### Issue 1 — Severity: suggestion
- File: tests/tools/architecture-start-tests/architecture-start-documents-tests.cs:21
- Description: The skill and readme phrase lists hard-code the SDK pin (`"11.0.100"`) and the
  install command as literals. When `global.json` moves to another feature band, `SdkProbe_Given_`
  fails, the fixer updates `ArchitectureStartUseCases.SdkVersion`, and the documents test keeps
  passing while `SKILL.md` still says `11.0.100` and `dotnetup sdk install 11.0.100`. The stated
  goal is that the model, skill, and readme "stay in agreement"; this is the one fact that is
  most likely to move, and nothing ties the text to the constant.
- Suggestion: Build those phrases from `ArchitectureStartUseCases.SdkVersion` and
  `ArchitectureStartUseCases.SdkInstallCommand` (skill), and assert the readme names the same
  version or the `global.json` link. Derive `SdkFeatureBand` from `SdkVersion` too, so a single
  constant moves.
- Status: open

### Issue 2 — Severity: suggestion
- File: tests/tools/architecture-start-sandbox/architecture-start-sandbox-support-tests.cs:239
- Description: Two scenarios are marked reached on checks that do not measure what the scenario id
  names. `dotnetup-when-sdk-missing` passes when the live machine **has** an 11.0 SDK and the
  install-command constant equals its own literal; nothing in the sandbox runs the missing-SDK
  branch or `dotnetup`. `brand-options` (line 159) writes `ProductName` and reads the same text
  back; the only real signal is that the `sourceName` rewrite produced `"NorthwindTraders"`, which
  the failure message names but the scenario id does not. The model test then reports every
  extend as covered by a "concrete sandbox verification scenario" (Requirement 1), which overstates
  the missing-SDK branch. Running `dotnetup` without an SDK is not feasible inside a runfile that
  runs on `dotnet`, so the gap is acceptable; it is unstated.
- Suggestion: Say so in the sandbox Design region: the missing-SDK branch is proved by the pure
  `SdkIsInstalled` / `SdkInstallCommand` probe in `SdkProbe_Given_`, and the sandbox only confirms
  the live SDK satisfies the pin; `brand-options` proves the `sourceName` rewrite reaches
  `BrandOptions.ProductName` and that the key is editable. Optionally rename the scenario ids to
  match (for example `sdk-probe`, `brand-product-name`) and keep the map in step.
- Status: open

### Issue 3 — Severity: nit
- File: skills/tw-architecture-start/SKILL.md:18
- Description: Step 1 says "`global.json` at the template root pins the SDK" and "Use the
  `version` value from `global.json` when it differs". The agent runs step 1 before step 3 installs
  the template and step 4 generates it, so on the URL-to-app path there is no `global.json` to read
  yet. Only inside an already generated app (where the skill also ships) is the file present.
- Suggestion: Name the pin as the template's SDK (`11.0.100` today) for the pre-install check, and
  point at the generated app's `global.json` as the place to re-check after step 4.
- Status: open

### Issue 4 — Severity: nit
- File: tests/tools/architecture-start-tests/architecture-start-documents-tests.cs:58
- Description: The repo-root walk is written three times: a private `RepoRoot()` in `Skill_Given_`
  (line 58), another in `Readme_Given_` (line 103), and a `file static class Repo` in
  `architecture-start-use-cases-tests.cs`. The `file` modifier is what forces the copies.
- Suggestion: One `internal static class` (for example in its own file in the test project) used
  by both test files.
- Status: open
