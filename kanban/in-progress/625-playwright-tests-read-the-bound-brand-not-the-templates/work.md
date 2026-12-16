# Work

## Goal (implementer restatement)

The Playwright suites and the other UI checks that look at the painted shell still expect the template brand: the purple seed `#55409c`, the horizontal logo file, a 48px logo, a purple Fluent ramp, and the secondary link color `rgb(0, 133, 178)`. A generated app that only changes `BrandOptions` in web-server `appsettings.json` then fails those suites even though the shell code is untouched.

This task makes every expected color, logo source, and logo size come from the `BrandOptions` the app under test is bound to, or from the same derivation the shell uses (the primary role for the header, the secondary role for breadcrumb links, logo height for the measured box and `/brand.css`, and the Fluent ramp's hue from the seed). The suites then pass in an instance whose only brand change is that configuration section. A test proves it by running those suites against a non-template `BrandOptions`. `tw-brand` says a brand change does not require a test edit.

Acceptance:

- No Playwright or UI assertion hard-codes the template seed, logo file, logo size, or secondary link color. Each one reads the bound brand.
- The same suite methods pass when the host is bound to a brand that is not the template.
- `tw-brand` tells the next rebrand not to edit those tests.

## Brand literals

Playwright, replaced with the host's `BrandOptions`:

- `first-paint-playwright-tests.cs`: `data-theme-color="#55409c"`, `images/timewarp-horizontal.svg`, header `rgb(85, 64, 156)`, logo height 48, `--twe-primary: #55409c`, `--twe-logo-height: 48px`, and the purple-ramp check (`red > green && blue > green`).
- `narrow-shell-playwright-tests.cs`: desktop `timewarp-horizontal.svg`, narrow `icon-192.png`.
- `breadcrumb-playwright-tests.cs`: link color `rgb(0, 133, 178)` (the secondary role). The current-crumb color `rgb(59, 63, 77)` is `--twe-ink-2`, a neutral, and stays.

Other UI, replaced with the `BrandOptions` the renderer is given:

- `design-system-page-contract-tests.cs`: product name `TimeWarp.Architecture`, seed `#55409c`, and the `Harmonized` label (from `ExactRamp`).
- `time-warp-page-render-tests.cs`: default logo source, alt, width, and height.

Left as tests of the type's own defaults or of a brand the test itself applies, not of the running shell's appsettings:

- `brand-options-tests.cs` pins `new BrandOptions()` and the stylesheet of that default.
- `brand-documents-tests.cs` applies a sample section and asserts that sample, and names the template marks that must be absent.
- Screenshot fixture pixels and dark-theme paper colors are not brand roles.

## Results

Playwright and UI shell checks no longer hard-code the template brand. Theme color, logo source, logo size, the header's primary role, breadcrumb link color, and the Fluent ramp's hue are read from the BrandOptions the host is bound to. Suites_Given_A_Rebranded_Host_ runs those same methods against a non-template section (Northwind Traders, seed `#0b6e4f`, logo `icon-512.png`, height 40), and tw-brand says a brand change does not need a test edit. The first-paint measure script's keys match the ShellMetrics constructor names, so the boxes bind after the type-stem rename.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev test --no-build --max-parallel 1` of the six files below.

Expect: the build reports 0 errors and 0 warnings. Each file passes. On the rebranded host the header is `rgb(11, 110, 79)`, the desktop logo path contains `icon-512.png`, the logo box is 40px tall, breadcrumb links are `rgb(194, 87, 26)`, and the Fluent ramp is not default blue and stays within 45° of seed `#0b6e4f`.

These files are MTP project tests, not standalone runfiles (no `#if !JARIBU_MULTI`). CI runs them. `./bin/dev deps check` was not run; no package reference changed.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 70.8s. An earlier build of this tree failed CA1307 (`string.StartsWith(char)`); that call now passes `StringComparison.Ordinal`, and this is the build of the tree being committed.
- `tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs` — PASS in 20.3s. Rerun after the measure-script key fix: `./bin/dev test --no-build --max-parallel 1` of this file and `bound-brand-playwright-tests.cs`. The first six-file run failed here with NullReferenceException because `appBar` did not bind to `AppBarBox`. CI runs it.
- `tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs` — PASS in 40.9s on `./bin/dev test --no-build --max-parallel 1` of the six files. CI runs it.
- `tests/container-apps/web/web-spa-playwright-tests/breadcrumb-playwright-tests.cs` — PASS in 43.2s on that same six-file run. CI runs it.
- `tests/container-apps/web/web-spa-playwright-tests/bound-brand-playwright-tests.cs` — PASS in 86.2s on the rerun above. The first six-file run failed the same unbound `AppBarBox`. CI runs it.
- `tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-page-contract-tests.cs` — PASS in 10.4s on the six-file run. CI runs it.
- `tests/container-apps/web/web-spa-integration-tests/components/time-warp-page-render-tests.cs` — PASS in 10.2s on the six-file run. CI runs it.

### Review

- Round 1 (effort 2, roster: general): 1 bug open, 0 suggestion, 0 nit. M1: the drawer Playwright
  suite waits for `"Welcome to TimeWarp.Architecture"` (`drawer-page-asserts.cs:124`), which comes
  from `BrandOptions.ProductName`. Disposition pending a fix pass.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.

## Checklist additions

None.

## Refactor proposal

None. The measure-script keys now match the ShellMetrics constructor parameter names, and that constraint is in the file's Design region.

## Spec corrections

None.

## Session

- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28037-bce2-7d81-b118-eb01f5b4eede, max-turns 500, Done — 2026-12-16T19:24:23Z
- Review oracle round 1: Claude Code (claude-opus-5-5), effort 2, roster general, turn cap 120 — 1 open bug (M1), fix pass requested — 2026-12-17
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session dc665ff4-38e9-4bd9-8f26-2a3083ede4aa, max-turns 120, artifacts general.md, merged.md — 2026-12-16T19:27:35Z

## Review

- Round 1: Blocked — open M1
