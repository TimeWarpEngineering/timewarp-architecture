# Round 1 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: tests/container-apps/web/web-spa-playwright-tests/drawer-page-asserts.cs:124
- Description: The drawer Playwright suite waits for the literal `"Welcome to TimeWarp.Architecture"`,
  which `HomePage.razor:11` builds from `BrandOptions.ProductName`. An instance that changes only
  `ProductName` in web-server `appsettings.json` times out there (30s) and fails
  `drawer-playwright-tests.cs:137`. The task requires every brand literal in the Playwright and UI
  tests be replaced and the suites pass unchanged under a configuration-only rebrand; this one is
  missing from the `## Brand literals` inventory and from the rebranded run.
- Suggestion: Read `BoundBrand.Read(hostGraph).ProductName` in `drawer-playwright-tests.cs` and pass
  the expected heading to the assert (or wait on a brand-neutral Home marker). Add the drawer method
  to `Suites_Given_A_Rebranded_Host_` with the same `configure` overload pattern, record the run in
  `## Results`, and name the drawer suite in the `tw-brand` Verify bullet
  (`skills/tw-brand/SKILL.md:115`).
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None (single reviewer).

## Checked and not raised

- Derivations match the shell: header `--twe-primary`, breadcrumb `--twe-link` → `--twe-secondary`
  in light mode, `/brand.css` trims values, `data-theme-color` is `NormalizedSeedColor`.
- The measure-script key rename (`appBarBox`, `logoBox`, `searchBox`, `searchInputBox`) fixes a
  mismatch already on `master` against the `ShellMetrics` record; the constraint is in the Design region.
- `catalog-agent-feedback-page-context-tests.cs` seeds its own page-context JSON with the template
  heading and asserts that seed; it does not read the rendered page, so a rebrand does not break it.
- `time-warp-page-render-tests.cs` custom block now reads back the sample `BrandOptions` instead of
  literals; `EffectiveLogoAlt` keeps its own literal tests in `brand-options-tests.cs:89-104`, so the
  oracle is not lost.
- Recorded gates: `./bin/dev build` 0/0 and the six touched test files pass, including the
  rebranded class on the rerun after the key fix.

## Evidence

No screenshots were listed under `evidence/` for this review; none viewed.
