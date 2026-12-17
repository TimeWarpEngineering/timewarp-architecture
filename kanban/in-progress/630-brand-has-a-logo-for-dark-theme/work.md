# Task 630 work

## Goal (implementer restatement)

A brand whose wordmark is dark ink cannot be read on the dark header. Give `BrandOptions` an
optional second logo for the dark theme and draw it wherever the brand logo is drawn.

Acceptance:

- `BrandOptions.LogoSrcDark` exists, defaults to empty, and an empty value means `LogoSrc` is
  drawn on both themes. A generated app that never sets it renders exactly what it rendered before.
- The app-bar logo (`TimeWarpPage`), the focused-page logo (`TimeWarpFocusedPage`: login, logout),
  and the design-system Brand card pick the logo by `body[data-theme]`. The choice is CSS keyed on
  that attribute, which `BrandThemeScript` sets before any body content paints from the stored
  mode or the OS preference, and which Fluent flips on the theme toggle. So there is no flash of the
  wrong logo and no WebAssembly dependency.
- `GET /brand.json` writes `LogoSrcDark`, so the SPA binds the same value after hydration.
- The validator applies the `LogoSrc` asset rule to the dark logo when it is set.
- `tw-brand` and the Brand sample (and its snippet) document the key.
- Tests: binding and fallback, the validator, the `/brand.json` round trip and served document,
  render tests for both cases (dark logo set and unset), and a browser check that the visible
  logo on the dark theme is `LogoSrcDark` when set and `LogoSrc` when not.
- Version bump.

## Results

`BrandOptions` gains an optional `LogoSrcDark`. When it is empty, `LogoSrc` is used on both
themes, and the markup is the same as before. When it is set, the app bar (`TimeWarpPage`), the
login and logout pages (`TimeWarpFocusedPage`), and the `/DesignSystem` Brand card each render a
second logo image. Their isolated CSS shows one image or the other by `body[data-theme]`.
`BrandThemeScript` sets that attribute from the stored mode or the OS preference before any body
content paints, and the theme button flips it, so the right logo paints first, before
WebAssembly starts, and follows the toggle. A `<picture>` media query would follow only the OS,
so the choice is made in CSS. `/brand.json` writes the key, so the hydrated SPA binds the same
value. The validator applies the `LogoSrc` asset rule to `EffectiveLogoSrcDark`. `tw-brand`, the
web-server `appsettings.json` section (an empty `LogoSrcDark` plus its `_comment`), and the Brand
card (subtitle, a "Dark logo" line, and the usage snippet) document the key.

### How to validate

Gates (this tree):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test` on the four changed test files, in one call: PASS (4 passed, 0 failed). The dark-theme file ran again after the Brand-card step was added: PASS (1 passed).
  - `tests/container-apps/web/web-spa-integration-tests/configuration/brand-options-tests.cs`: passed (validator, binding, `EffectiveLogoSrcDark` fallback, `/brand.json` round trip with `LogoSrcDark` set).
  - `tests/container-apps/web/web-spa-integration-tests/components/time-warp-page-dark-logo-render-tests.cs` (new, part of `TimeWarpPage_Should_`): passed (markup with and without `LogoSrcDark` on the app bar and the focused page).
  - `tests/container-apps/web/web-server-integration-tests/brand-documents-tests.cs`: passed (served `/brand.json` binds `LogoSrcDark`; the prerendered page carries both srcs).
  - `tests/container-apps/web/web-spa-playwright-tests/dark-theme-playwright-tests.cs`: passed (`DarkLogo_Should_Paint_First_On_Dark_And_Follow_The_Toggle`, `NoDarkLogo_Should_Paint_LogoSrc_On_Dark`, and the existing four).
- `./bin/dev lint-skills` (skills changed): PASS, 17 linted.
- `ganda repo audit --fix`: PASS, 47 passed, 0 failed, 0 warnings; `--fix` changed no file.

Smoke:

1. Set `"LogoSrcDark": "icon-512.png"` in `web-server/appsettings.json` (or `BrandOptions__LogoSrcDark`), then `dev run`.
2. Open `/` with the OS in dark mode. Expect the header to paint `icon-512.png` from the first frame, with no wordmark flash.
3. Press the theme button. Expect the header to switch to `timewarp-horizontal.svg`, and back again on the next press.
4. Open `/Login` on the dark theme. Expect the dark logo.
5. Open `/DesignSystem/brand`. Expect the dark logo on the card and "Dark logo: icon-512.png".
6. Clear `LogoSrcDark`. Expect `LogoSrc` on both themes, and `/brand.json` to show `"LogoSrcDark":""`.

Evidence (`evidence/readme.md`; shots from the Playwright host, because `dev run` could not
bind its ports while the master worktree's AppHost held them):

- [evidence/time-warp-page.png](evidence/time-warp-page.png): dark first paint, app bar shows `LogoSrcDark`.
- [evidence/time-warp-page-light.png](evidence/time-warp-page-light.png): after the toggle to light, app bar shows `LogoSrc`.
- [evidence/time-warp-focused-page.png](evidence/time-warp-focused-page.png): `/Login` dark first paint.
- [evidence/brand-sample.png](evidence/brand-sample.png): `/DesignSystem/brand` on the dark theme.

### Review disposition

Round 1, roster general, effort 2. Counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0). Disposition: **clean**. No gates were re-run; the recorded build, targeted tests, skill lint, and audit cover the change. The restatement matches the task. Requirement 4's "file on disk" wording is the Spec corrections note, and it matches `IsAssetReference` (the rule `LogoSrc` already uses), so it is not a misread.

Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done

## Notes

- Version: `source/Directory.Build.props` is `2.0.0-beta.42`, and the newest tag is
  `v2.0.0-beta.41`, so beta.42 is unreleased and this change ships in it. No second bump.
- The dark image gets `data-qa="BrandLogoDark"` (`DesignSystemBrandLogoDark` on the card).
  `BrandLogo` stays on the `LogoSrc` image, so the existing suites that read it are unchanged. A
  Playwright suite that measures `[data-qa=BrandLogo]` while the theme is dark, on an app that
  sets `LogoSrcDark`, measures the hidden image. The template suites run light.
- `TimeWarpPage_Should_` was at 456 lines, and adding the test went over the 500-line TWA0038
  limit. The new test is a partial of the same class in its own file.

## Spec corrections

- Requirement 4, original: "The options validator refuses a dark logo path that does not resolve
  to a file, the same way it treats `LogoSrc`." Change: the validator applies the same asset-shape
  rule `LogoSrc` has (`BrandOptions.IsAssetReference`: a relative, root-relative, or http(s) path;
  no `..`, `//`, scheme, spaces, or query on a local path). `LogoSrc` is not checked for a file on
  disk, and an absolute URL cannot be, so "the same way" is the shape rule. The goal is unchanged.

## Learnings

The restatement matches the original task. Requirement 4 says the validator refuses a dark logo path that does not resolve to a file, the same way it treats `LogoSrc`. The code treats `LogoSrc` as an asset-shape rule (`BrandOptions.IsAssetReference`), not as a file on disk, and `EffectiveLogoSrcDark` uses that rule. The Spec corrections section already records that reading. It is not a misread.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 33315156-4072-4eeb-a880-8643b8730f6a, max-turns 500, Done — 2026-12-17T06:07:54Z
- Review oracle: general, effort 2, round 1, disposition clean. Grok, print mode, this task-work review node. 2026-12-17.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2829e-4d2f-7650-a088-fdf3256496b9, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-17T06:15:27Z
