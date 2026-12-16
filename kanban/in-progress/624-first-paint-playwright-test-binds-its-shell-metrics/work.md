# Work

## Goal (implementer restatement)

The first-paint Playwright test measures the shell in the page and deserializes that measurement into `ShellMetrics`. The script returns `appBar`, `logo`, `search`, and `searchInput`. The record properties are `AppBarBox`, `LogoBox`, `SearchBox`, and `SearchInputBox`. Those names do not match, so the boxes never bind. The colour checks can still pass, and the later box reads then throw `NullReferenceException`. In this template the test might also stop or pass before those reads. A test that never reaches them does not prove the shell geometry.

Acceptance:

- Run the template test and record whether the box assertions execute before the fix.
- The script keys and the record properties are the same names, and the box assertions run and pass.
- When a box is missing, the test fails with an assertion message before it reads that box. It does not throw a null reference.

## Results

The first-paint measurement script returns `appBarBox`, `logoBox`, `searchBox`, and `searchInputBox`, the same names as `ShellMetrics`. A selector that matches nothing returns a null box, a null computed style, or a null search-end line count, and the render-mode read returns a value instead of throwing. `AssertShellLayout` asserts each box and the search-end hint before it reads display, geometry, or the line count, and the settled comparison does not repeat that check. Before this change the template test reached `AssertShellLayout`, passed the colour checks, and threw `NullReferenceException` on `AppBarBox.Height` because those four boxes deserialized as null. A missing `.twe-appbar` then threw inside the page script before any box assertion, and a missing `.search-end` was reported as `"Ctrl-K" wrapped`. After the change the same test binds the boxes (app bar 54px, logo 48px, search 520px) and the box assertions pass. `MissingBox_Should_FailWithAnAssertion` runs that script on a page with no app bar and fails with the assertion that the app bar box is missing. `MissingSearchEnd_Should_FailWithAnAssertion` runs it on a page that has the boxes and no `.search-end` and fails with the assertion that the search-end hint is missing.

### How to validate

Smoke: `./bin/dev test --no-build tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs`

Expect: the class run passes. The log shows non-null boxes for js-off, pre-interactive, and settled (app bar height 54, logo height 48, search width 520, search-end lines 1), and `MissingBox_Should_FailWithAnAssertion` and `MissingSearchEnd_Should_FailWithAnAssertion` pass. This file is not a standalone runfile (no `#if !JARIBU_MULTI` guard). `./bin/dev test <file>` runs the class; CI runs the Playwright suite nightly.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 177.3s. Log: `artifacts/dev-logs/build.log`.
- `./bin/dev test --no-build tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs` — PASS 1 passed, 0 failed in 18.3s. Class `FirstPaintPlaywright_.FirstPaint_Given_PrerenderedShell` +5/x0 (Components, FirstPaint, MissingBox, MissingSearchEnd, Rail). Log: `artifacts/dev-logs/test.log`.
- `./bin/dev deps check` — not run. The change does not edit a package reference.

### Review

- Round 1: effort 1, roster `general`. Findings: 1 bug (M1) fixed, 1 nit (M2) fixed, 0 open.
- M1: `css` returns null when the element is missing, and the search-end and render-mode reads do
  too. `AssertShellLayout` calls `RequireBoxes` first. `MissingBox_Should_FailWithAnAssertion`
  runs the script on a page with no app bar.
- M2: the comparison loop no longer calls `RequireBoxes`. The Design line says
  `AssertShellLayout` asserts each box before it is read.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- Round 2: effort 2, roster `general`. M1 and M2 checked and fixed. M3 and M4 fixed on this pass.
  A missing `.search-end` is `int?` null, and the layout check says the search-end hint is missing
  before it counts lines. The Design line names `ReadShellMetricsAsync`. Counts after this pass:
  bug 0 open / 1 fixed, nit 0 open / 3 fixed. Paths:
  `review/round-2/general.md`, `review/round-2/merged.md`.
- Round 3: effort 1, roster `general`. M3 and M4 checked and fixed on `1aacd4cc7`. No new
  findings. Final counts: bug 0 open / 1 fixed / 0 wontfix, suggestion 0, nit 0 open / 3 fixed /
  0 wontfix.
- Disposition: **clean** (3 rounds, 0 open, no wontfix, no escalation). Paths:
  `review/review-framework.md`, `review/round-3/general.md`, `review/round-3/merged.md`,
  `review/disposition.md`.

## Session

- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27fd8-02ad-7763-b364-cbbfa354aa25, max-turns 500, Done — 2026-12-16T17:25:18Z
- Review oracle round 1: reviewer (claude, model claude-opus-5-5), effort 1, roster general, max-turns 80. Result: fix pass needed for M1 and M2 (2026-12-17).
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8a18ade2-e30b-4d95-9e45-2fa2784a5208, max-turns 80, artifacts general.md, merged.md — 2026-12-16T17:28:13Z
- Implement-fix-2: implemented by implementer-grok (grok, vendor xai, model grok-4.7), 2026-12-17. Fixed M1 and M2.
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27fe5-cb6f-7750-ad76-57bef622f561, max-turns 500, Done — 2026-12-16T17:39:21Z
- Review oracle round 2: reviewer (claude, model claude-opus-5-5), effort 2, roster general, max-turns 120. Result: fix pass needed for M3 and M4 (2026-12-17).
- Implement-fix-3: fixed M3 and M4 (2026-12-17). A missing `.search-end` is a null line count, and the assertion names the missing hint. The Design line names `ReadShellMetricsAsync`.
- Implement oracle: implement-fix-3 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27ff1-f6df-7621-9b15-5476cc59b8b5, max-turns 500, Done — 2026-12-16T17:49:58Z
- Review oracle round 3: reviewer (claude, model claude-opus-5-5), effort 1, roster general, max-turns 80. Result: M3 and M4 fixed, no new findings, disposition clean (2026-12-17).

## Review

- Round 1: M1 and M2 fixed on the live ledger. Review round 2 confirmed them.
- Round 2: M3 and M4 fixed on the live tree. Review round 3 confirmed them.
- Round 3: Done
## Checklist additions

None.

## Refactor proposal

None.

## Spec corrections

None.

## Parked

2026-12-16 at ci: No CI checks ran on PR #829 into fix/crunchit-regen (waited 10m; saw no workflow run for head 80b04e3); a workflow on fix/crunchit-regen triggers pull_request, but no check registered; checked .github/workflows/workflow.yml on fix/crunchit-regen: its pull_request trigger has no paths filter, so a filter is not the cause; GitHub starts no pull_request run while a pull request conflicts with its base, and a later push to fix/crunchit-regen starts none; once the head merges cleanly with fix/crunchit-regen, a push to the head starts a run. Refusing merge. Exception only: --allow-no-ci merges unverified.

No failing command output.
