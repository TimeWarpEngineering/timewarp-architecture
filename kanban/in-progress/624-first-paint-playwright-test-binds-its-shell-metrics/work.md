# Work

## Goal (implementer restatement)

The first-paint Playwright test measures the shell in the page and deserializes that measurement into `ShellMetrics`. The script returns `appBar`, `logo`, `search`, and `searchInput`. The record properties are `AppBarBox`, `LogoBox`, `SearchBox`, and `SearchInputBox`. Those names do not match, so the boxes never bind. The colour checks can still pass, and the later box reads then throw `NullReferenceException`. In this template the test might also stop or pass before those reads. A test that never reaches them does not prove the shell geometry.

Acceptance:

- Run the template test and record whether the box assertions execute before the fix.
- The script keys and the record properties are the same names, and the box assertions run and pass.
- When a box is missing, the test fails with an assertion message before it reads that box. It does not throw a null reference.

## Results

The first-paint measurement script now returns `appBarBox`, `logoBox`, `searchBox`, and `searchInputBox`, the same names as `ShellMetrics`. A selector that matches nothing returns null, and the test asserts each box before it reads the box. Before this change the template test reached `AssertShellLayout`, passed the colour checks, and threw `NullReferenceException` on `AppBarBox.Height` because those four boxes deserialized as null. After the change the same test binds the boxes (app bar 54px, logo 48px, search 520px) and the box assertions pass. A payload that omits the app bar box fails with an assertion that the app bar box is missing.

### How to validate

Smoke: `./bin/dev test --no-build tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs`

Expect: the class run passes. The log shows non-null boxes for js-off, pre-interactive, and settled, and `MissingBox_Should_FailWithAnAssertion` passes. This file is not a standalone runfile (no `#if !JARIBU_MULTI` guard). `./bin/dev test <file>` runs the class; CI runs the Playwright suite nightly.

Before the fix, `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs --filter-method FirstPaint_Should_MatchTheSettledShell` failed in 80.8s. `FirstPaint_Should_MatchTheSettledShell` threw `NullReferenceException` at `AssertShellLayout` after the colour checks. The log line was `AppBarBox = , LogoBox = , SearchBox = , SearchInputBox = ` with `AppBarDisplay = flex`. The box `ShouldBe` calls did not run.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 124.9s. Log: `artifacts/dev-logs/build.log`.
- `./bin/dev test --no-build tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs` — PASS 1 passed, 0 failed in 18.7s. Class `FirstPaintPlaywright_.FirstPaint_Given_PrerenderedShell` +4/x0 (Components, FirstPaint, MissingBox, Rail). Log: `artifacts/dev-logs/test.log`.
- `./bin/dev deps check` — not run. The change does not edit a package reference.

### Review

- Round 1: effort 1, roster `general`. Findings: 1 bug open (M1), 1 nit open (M2). There is no
  disposition yet. A fix pass is needed for M1 and M2.
- M1: a missing `.twe-appbar` makes the in-page `css` helper throw before `RequireBoxes` runs, so
  that box does not fail with an assertion. The regression test uses a payload the script cannot
  produce.
- M2: the `RequireBoxes` calls in the comparison loop are redundant.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.

## Session

- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a27fd8-02ad-7763-b364-cbbfa354aa25, max-turns 500, Done — 2026-12-16T17:25:18Z
- Review oracle round 1: reviewer (claude, model claude-opus-5-5), effort 1, roster general, max-turns 80. Result: fix pass needed for M1 and M2 (2026-12-17).
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8a18ade2-e30b-4d95-9e45-2fa2784a5208, max-turns 80, artifacts general.md, merged.md — 2026-12-16T17:28:13Z

## Review

- Round 1: Blocked — open M1, M2
