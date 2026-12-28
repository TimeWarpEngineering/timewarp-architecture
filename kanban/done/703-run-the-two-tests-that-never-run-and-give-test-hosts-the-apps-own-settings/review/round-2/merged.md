# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: bdd85b76b647a9f3ac8576871a38e8d77774302e..689c0260caa9225ecab575e7aef065734b892e71
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-spa-playwright-tests/screenshot-path-guard-tests.cs:52

Violation. The dev CLI tests built their kanban strings from a shared prefix so the screenshot path guard no longer matched them, which hid the guard's false positive. Fixed: the plain literals are restored (tests/tools has no diff from the merge base), workflow-path-fixture.cs and its global using are deleted, and the guard exempts the four classifier test files by exact relative path with the reason in its Design region. The kanban strings in those files are only classifier inputs or string comparisons and are never opened. Every other test file is still scanned.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/program-104-sunny-paths-tests.cs:10

Opportunity. The Design region justified PostConfigure with the settings layering this change removed. Fixed: it now says PostConfigure enables Tip and MeteredCapability and pins a public dead PayTo address independently of the Development defaults, which matches the code. PostConfigure is unchanged, and a search found no other comment with the old claim.

## Reviewer summary

Round 2 reviewed the fix pass (c1f9e08c7, with 689c0260c as head). Both round 1 findings are fixed and I found nothing new, so the disposition is clean.

- M1: the four dev CLI test files are back to plain "kanban/..." literals and match the merge base. The shared fixture and its global using are gone. The screenshot path guard now skips exactly those four files by relative path and gives the reason in its Design region.
- M2: the Program 104 Design region no longer describes the removed settings layering. Its new text matches the PostConfigure code, which is unchanged.

I ran no build, test or audit. The recorded fix-pass results cover this delta: a clean build, 18 of 18 targeted selections passing (including the guard and both paid-surface suites), and an audit with 0 failures and 2 warnings. The full Playwright suite was not rerun after the fix. Its three round 1 failures passed on targeted reruns.

I added the round 2 disposition to Results in work.md and left it unstaged. Follow-up: the Jaribu change to report skipped void test methods is described in Results and still needs its own task there.
