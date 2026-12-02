# Round 1 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: tests/tools/architecture-start-tests/architecture-start-documents-tests.cs:21
- Description: The skill phrase list hard-codes `"11.0.100"` (and the install command text) instead
  of reading `ArchitectureStartUseCases.SdkVersion` / `SdkInstallCommand`. After a `global.json`
  bump and a constant update, the skill can still say `11.0.100` and the test still passes. The
  task's goal is that model, skill, and readme stay in agreement.
- Suggestion: Build the SDK phrases from the constants; derive `SdkFeatureBand` from `SdkVersion`;
  have the readme assertion name the same version (or its `global.json` link).
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: tests/tools/architecture-start-sandbox/architecture-start-sandbox-support-tests.cs:239
- Description: `dotnetup-when-sdk-missing` passes when the live SDK is present plus a
  constant-equals-literal check; it never exercises the missing-SDK branch. `brand-options` (line
  159) writes `ProductName` and reads it back; its real signal is the `sourceName` rewrite. The
  limits are reasonable (a runfile cannot run without an SDK) but unstated, and the model test's
  "every extend maps to a concrete sandbox scenario" overstates the missing-SDK branch.
- Suggestion: State in the sandbox Design region what each of these two scenarios proves and that
  the missing-SDK branch is proved by `SdkProbe_Given_`; optionally rename the ids to match and
  keep `ArchitectureStartUseCases.Maps` in step.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: skills/tw-architecture-start/SKILL.md:18
- Description: Step 1 tells the agent to read `global.json` "at the template root" before the
  template is installed or generated; on the URL-to-app path that file does not exist yet.
- Suggestion: Give the pin as the template's SDK (`11.0.100` today) for the pre-install check and
  name the generated app's `global.json` for the re-check after step 4.
- Source: general
- Disposition notes:

### M4 — Severity: nit — Status: open
- File: tests/tools/architecture-start-tests/architecture-start-documents-tests.cs:58
- Description: Repo-root lookup is copied three times (two private methods here, one
  `file static class Repo` in `architecture-start-use-cases-tests.cs`).
- Suggestion: One internal helper shared by both test files.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

No screenshots were listed under `evidence/` for this round, and the change has no UI surface
(skill text, readme, test code). None were viewed.

Read for verification (no commands beyond read-only `git diff` / `grep`; no gate was run):
`global.json`; `.template.config/template.json` (`sourceName`, flag defaults, `appNameKebab`
`dnsLabel` transform); `source/container-apps/web/projects/web-server/appsettings.json`
(`BrandOptions.ProductName`); `tools/dev-cli/services/test-groups.cs` (the new
`tests/tools/architecture-start-tests` project lands in the `fast` group, so CI runs it);
`tools/dev-cli` `Git.FindRoot()` call sites; `skills/tw-deploy/SKILL.md` (`aspire setup` bundle
note); `kanban/done/531-…/task.md` (the PAL_SEHException exit 134 under
`artifacts/template-smoke/work/<App>` is a known local long-path coverage-profiler abort, which
supports the sandbox's narrowing to `dev test --project timewarp-testing`).

## Notes (not findings)

- The sandbox runfile is standalone and is in no CI lane or nightly job, so it runs only by hand.
  Requirement 4 asks for a "Jaribu runfile / test lane", which a runfile satisfies. Putting it on
  the nightly matrix would be a separate task.
- `dev self-install` and the proof gates run in the template-smoke `SmokeDefault` app under the
  machine `HOME`, not in the clean-HOME `NorthwindTraders` app. The Design region gives the reason:
  a branch build cannot restore unpublished platform pins from nuget.org. Accepted as documented.
