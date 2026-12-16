# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch vs `master`: `skills/tw-brand/SKILL.md`, the five changed test files, the two new Playwright files (`bound-brand.cs`, `bound-brand-playwright-tests.cs`), and the Playwright and UI test call sites they reach.

## Summary

The change moves the first-paint, narrow-shell, and breadcrumb Playwright suites and two UI render
contracts off the template brand. Each expected color, logo source, and logo size now comes from
`IOptions<BrandOptions>` on the started host, through the same derivations the shell uses. The
derivations are correct: header frame is `--twe-primary` (`TimeWarpPage.razor.css:64`), breadcrumb
link is `--twe-link` → `--twe-secondary-text` → `--twe-secondary` (`tokens.css:46,83`), `/brand.css`
writes `value.Trim()` (`brand-stylesheet.cs:135`), and `App.razor:70` writes `NormalizedSeedColor`.
`Suites_Given_A_Rebranded_Host_` reruns the five methods under a `PostConfigure<BrandOptions>`
sample, and the recorded run passed. The measure-script key rename fixes a real break on `master`
(the keys were `appBar`/`logo`/… while the `ShellMetrics` record has `AppBarBox`/`LogoBox`/…).
One brand literal in the Playwright project was missed.

## Issues

### Issue 1 — Severity: bug
- File: tests/container-apps/web/web-spa-playwright-tests/drawer-page-asserts.cs:124
- Description: `AssertLeavingThePageRemovesTheOpenDrawerAsync` waits for the text
  `"Welcome to TimeWarp.Architecture"`. `HomePage.razor:11` builds that heading as
  `"Welcome to " + BrandOptions.ProductName`. In an instance whose only brand change is
  `BrandOptions.ProductName` in web-server `appsettings.json`, the wait times out after 30s and
  `drawer-playwright-tests.cs:137` fails. The task requires that the Playwright suites pass
  unchanged in such an instance and that every brand literal in the Playwright and UI tests be
  listed; `work.md` `## Brand literals` does not list this one, and the rebranded run does not
  include the drawer suite, so the proof does not catch it.
- Suggestion: In `drawer-playwright-tests.cs`, read `BoundBrand.Read(hostGraph).ProductName` and
  pass the expected heading into `AssertLeavingThePageRemovesTheOpenDrawerAsync`, or wait on a
  brand-neutral marker of the Home page. Add the drawer method to `Suites_Given_A_Rebranded_Host_`
  (the `configure` overload pattern the other suites use), and name the drawer suite in the
  `tw-brand` Verify bullet (`skills/tw-brand/SKILL.md:115`), which lists only first-paint,
  narrow-shell, and breadcrumb.
- Status: open
