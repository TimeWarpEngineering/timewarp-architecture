# Work

## Goal (implementer restatement)

The Playwright suites and the other UI checks that look at the painted shell still expect the template brand: the purple seed `#55409c`, the horizontal logo file, a 48px logo, a purple Fluent ramp, the secondary link color `rgb(0, 133, 178)`, and the home heading `Welcome to TimeWarp.Architecture`. A generated app that only changes `BrandOptions` in web-server `appsettings.json` then fails those suites even though the shell code is untouched.

This task makes every expected color, logo source, logo size, and product-name heading come from the `BrandOptions` the app under test is bound to, or from the same derivation the shell uses (the primary role for the header, the secondary role for breadcrumb links, logo height for the measured box and `/brand.css`, the Fluent ramp's hue from the seed, and `Welcome to ` plus `ProductName` for the home card). The suites then pass in an instance whose only brand change is that configuration section. A test proves it by running those suites, including the drawer suite, against a non-template `BrandOptions`. `tw-brand` says a brand change does not require a test edit.

Acceptance:

- No Playwright or UI assertion hard-codes the template seed, logo file, logo size, secondary link color, or home product name. Each one reads the bound brand.
- The same suite methods, including the drawer leave-page wait, pass when the host is bound to a brand that is not the template.
- `tw-brand` names those suites and tells the next rebrand not to edit them.
- The branch merges `origin/master`. Task 624's first-paint measure script keeps its constructor-parameter keys, and a missing box or search-end hint stays an assertion. Those reads still come from the bound `BrandOptions`. The build and the touched Playwright and design-system tests pass, and the branch is pushed.
- The name-guard generation check follows the same read. The generated design-system contract still names its tests, expects the product name through `brandOptions.ProductName`, and does not contain the guarded client name that source-name replacement would write from a `TimeWarp.Architecture` literal.

## Brand literals

Playwright, replaced with the host's `BrandOptions`:

- `first-paint-playwright-tests.cs`: `data-theme-color="#55409c"`, `images/timewarp-horizontal.svg`, header `rgb(85, 64, 156)`, logo height 48, `--twe-primary: #55409c`, `--twe-logo-height: 48px`, and the purple-ramp check (`red > green && blue > green`).
- `narrow-shell-playwright-tests.cs`: desktop `timewarp-horizontal.svg`, narrow `icon-192.png`.
- `breadcrumb-playwright-tests.cs`: link color `rgb(0, 133, 178)` (the secondary role). The current-crumb color `rgb(59, 63, 77)` is `--twe-ink-2`, a neutral, and stays.
- `drawer-page-asserts.cs`: home heading `Welcome to TimeWarp.Architecture` (`HomePage` builds `Welcome to ` plus `ProductName`). The wait now takes that heading from the host's `BrandOptions`.

Other UI, replaced with the `BrandOptions` the renderer is given:

- `design-system-page-contract-tests.cs`: product name `TimeWarp.Architecture`, seed `#55409c`, and the `Harmonized` label (from `ExactRamp`).
- `time-warp-page-render-tests.cs`: default logo source, alt, width, and height.

Left as tests of the type's own defaults or of a brand the test itself applies, not of the running shell's appsettings:

- `brand-options-tests.cs` pins `new BrandOptions()` and the stylesheet of that default.
- `brand-documents-tests.cs` applies a sample section and asserts that sample, and names the template marks that must be absent.
- Screenshot fixture pixels and dark-theme paper colors are not brand roles.

## Results

Playwright and UI shell checks read colors, logos, and the home heading from the BrandOptions the host is bound to. Suites_Given_A_Rebranded_Host_ runs those methods, including the drawer, against Northwind Traders (seed `#0b6e4f`, logo `icon-512.png`, height 40). This branch merges origin/master: the first-paint measure script keeps task 624's ShellMetrics constructor-parameter keys, a missing box or search-end hint stays an assertion, and those checks still use the bound brand. The design-system contract keeps the bound-brand assertions and the templateRepository name guard. The name-guard probe now expects `brandOptions.ProductName` in the generated contract and rejects the guarded client name there, because a `TimeWarp.Architecture` literal is no longer what generation rewrites. tw-brand says a brand change does not need a test edit.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev test` of the name-guard file below. The earlier Playwright and design-system files stay as recorded on the previous tree.

Expect: the build reports 0 errors and 0 warnings. `RejectedName_Should_DropTheGuardAndKeepTheContract` passes: the generated contract contains `brandOptions.ProductName` and does not contain the guarded client name, `SourceProductName`, or a template-repository directive. On the rebranded host the header is `rgb(11, 110, 79)`, the desktop logo path contains `icon-512.png`, the logo box is 40px tall, breadcrumb links are `rgb(194, 87, 26)`, the Fluent ramp is not default blue and stays within 45° of seed `#0b6e4f`, and the drawer leave-page wait finds `Welcome to Northwind Traders`. A page with no app bar fails with `app bar box is missing`. A page with the boxes and no `.search-end` hint fails with `search-end hint is missing`.

These files are MTP project tests, not standalone runfiles (no `#if !JARIBU_MULTI`). CI runs them. `./bin/dev deps check` was not run; `./bin/dev --capabilities` has no `deps` command. The merge brings master's `TimeWarp.Amuru.Tools` package reference; this task did not add a pin.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 157.2s on the merged tree.
- `tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs` — PASS in 17.7s on `./bin/dev test --no-build --max-parallel 1` of this file, `bound-brand-playwright-tests.cs`, and `design-system-page-contract-tests.cs`. Not a standalone runfile (no `#if !JARIBU_MULTI`). CI runs it.
- `tests/container-apps/web/web-spa-playwright-tests/bound-brand-playwright-tests.cs` — PASS in 92.5s on that same run. It calls the first-paint, rail, narrow-shell, breadcrumb, and drawer methods against the non-template section. Not a standalone runfile (no `#if !JARIBU_MULTI`). CI runs it.
- `tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-page-contract-tests.cs` — PASS in 10.8s on that same run. Not a standalone runfile (no `#if !JARIBU_MULTI`). CI runs it.

Fix pass (ci fast `RejectedName_Should_DropTheGuardAndKeepTheContract`). `./bin/dev deps check` was not run; this pass edits no package reference.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 110.6s.
- `tests/tools/dev-cli-tests/design-system-name-guard-generation-tests.cs` — PASS in 18.1s (`Generate_Given_` 7.4s, `ShippingSources_Given_` 6.1s) on `./bin/dev test` of this file. Not a standalone runfile (no `#if !JARIBU_MULTI`). CI runs it.

### Review

- Round 1 (effort 2, roster: general): 1 bug open, 0 suggestion, 0 nit. M1: the drawer Playwright
  suite waited for `"Welcome to TimeWarp.Architecture"`. Fixed on this pass: the wait takes
  `Welcome to ` plus `BoundBrand.Read(hostGraph).ProductName`, `Suites_Given_A_Rebranded_Host_`
  calls that method, and the `tw-brand` Verify bullet names the drawer suite.
- Round 2 (effort 1, roster: general): re-review of the fix delta 2ec08424b. M1 verified fixed; no
  new findings. Final counts: bug 0 open / 1 fixed / 0 wontfix; suggestion 0; nit 0.
- Round 3 (effort 1, roster: general): re-review of the origin/master merge e0df6fc89. Task 624's
  missing-box and search-end assertions are kept, and the brand checks still read the bound
  `BrandOptions`. The templateRepository name guard is intact. No new findings. Final counts: bug
  0 open / 1 fixed / 0 wontfix; suggestion 0; nit 0.
- Round 4 (effort 1, roster: general): re-review of the CI fix 061cce0c0. The name-guard probe
  expects `brandOptions.ProductName` and rejects the guarded client name. The contract no longer
  has a source-name literal, and the PR states the reason. No new findings. Final counts: bug 0
  open / 1 fixed / 0 wontfix; suggestion 0; nit 0.
- Disposition: **clean** (4 rounds, 0 open, no wontfix, no escalations).
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`,
  `review/round-2/general.md`, `review/round-2/merged.md`, `review/round-3/general.md`,
  `review/round-3/merged.md`, `review/round-4/general.md`, `review/round-4/merged.md`,
  `review/disposition.md`.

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
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28053-1762-7df3-8961-389f1b1ed8a3, max-turns 500, Done — 2026-12-16T19:38:14Z
- Review oracle round 2: Claude Code (claude-opus-5-5), effort 1, roster general, turn cap 80 — M1 fixed, 0 open, disposition clean — 2026-12-17
- Implement oracle: merged origin/master into the task branch. The first-paint file keeps task 624's constructor-parameter keys and missing-box assertions, and the brand checks still read BrandOptions — 2026-12-17
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28156-5eb5-7f80-85fd-bc74fe7b02cd, max-turns 500, Done — 2026-12-17T00:26:17Z
- Review oracle round 3: Claude Code (claude-opus-5-5), effort 1, roster general, turn cap 80. Reviewed the merge delta e0df6fc89: 0 new findings, disposition clean — 2026-12-17
- Implement-fix-4: ci (fast) on f673203 failed `RejectedName_Should_DropTheGuardAndKeepTheContract` because the generated contract no longer contains a rewritten `TimeWarp.Architecture` literal. The probe now requires `brandOptions.ProductName` and rejects the guarded client name. `ci (publish)` on the same run failed in setup-ci while installing SDK 11.0.101; the other jobs installed that SDK. — 2026-12-17
- Implement oracle: implement-fix-4 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28183-baf4-7de0-91d5-29805b9f979d, max-turns 500, Done — 2026-12-17T01:10:20Z

- Review oracle round 4: Claude Code (claude-opus-5-5), effort 1, roster general, turn cap 80. Reviewed the CI fix 061cce0c0: 0 new findings, disposition clean — 2026-12-17

## Review

- Round 1: M1 fixed on the implement-fix pass. The drawer wait reads the bound product name, and the rebranded host runs that method.
- Round 2: Done
- Round 3: Done
- Round 4: Done
## Parked

2026-12-16 at ci: No CI checks ran on PR #831 into fix/crunchit-regen (waited 10m; saw no workflow run for head 9f46958); a workflow on fix/crunchit-regen triggers pull_request, but no check registered; checked .github/workflows/workflow.yml on fix/crunchit-regen: its pull_request trigger has no paths filter, so a filter is not the cause; GitHub starts no pull_request run while a pull request conflicts with its base, and a later push to fix/crunchit-regen starts none; once the head merges cleanly with fix/crunchit-regen, a push to the head starts a run. Refusing merge. Exception only: --allow-no-ci merges unverified.

No failing command output.

Resolved on 2026-12-17: the pull request targets master, and this pass merged origin/master so the head is no longer in conflict.
