# Round 2 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: tests/tools/architecture-start-tests/architecture-start-documents-tests.cs:21
- Description: Skill and readme SDK phrases were hard-coded instead of read from the model.
- Source: general (round 1)
- Disposition notes: Phrases now come from `SdkVersion`, the derived `SdkFeatureBand`, and
  `SdkInstallCommand`; the readme badge is built from the band. Verified in `ae13bb464`.

### M2 — Severity: suggestion — Status: fixed
- File: tests/tools/architecture-start-sandbox/architecture-start-sandbox-support-tests.cs:251
- Description: `dotnetup-when-sdk-missing` and `brand-options` claimed checks the runfile did not make.
- Source: general (round 1)
- Disposition notes: Renamed to `sdk-probe` and `brand-product-name` in the runfile and in
  `ArchitectureStartUseCases.Maps`; the brand scenario now fails when `sourceName` did not
  rewrite `ProductName`; both Design regions state the limits. No stale ids remain.

### M3 — Severity: nit — Status: fixed
- File: skills/tw-architecture-start/SKILL.md:18
- Description: Step 1 pointed at `global.json` before it exists.
- Source: general (round 1)
- Disposition notes: Step 1 now gives the template pin before install and the generated app's
  `global.json` after step 4.

### M4 — Severity: nit — Status: fixed
- File: tests/tools/architecture-start-tests/architecture-start-repo.cs:13
- Description: Repo-root walk copied three times.
- Source: general (round 1)
- Disposition notes: One internal `ArchitectureStartRepo.RepoRoot()`; copies removed.

No new findings on the fix delta.

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

No screenshots were listed under `evidence/` for this round, and the change has no UI surface
(skill text, readme, test code). None were viewed.

Read for verification (read-only `git show` / `git diff` / `rg`; no gate or targeted command was
run): commit `ae13bb464`; `tests/tools/architecture-start-tests/global-usings.cs`;
`tests/tools/architecture-start-sandbox/architecture-start-sandbox-tests.cs` (`#:include` list);
`rg` for the old and new sandbox ids outside `kanban/`; `task.md` `## Results`,
`### How to validate`, and `## Goal (implementer restatement)`.
