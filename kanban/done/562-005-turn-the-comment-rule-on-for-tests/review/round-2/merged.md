# Round 2 — merged findings
**Date:** 2026-12-04
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: tests/common/timewarp-testing/global-suppressions.cs:5 (and the round-1 list)
- Description: Purpose and why/guard comments deleted instead of moved.
- Source: general (round 1)
- Disposition notes: 437013404 adds Purpose regions to the eight files that had none and Design
  entries naming the member for every listed guard; the agent-key-proof entry is whole again.
  The pass covered about 30 more files beyond the examples. Verified in round 2.

### M2 — Severity: suggestion — Status: fixed
- File: tests/analyzers/timewarp-architecture-sourcegenerator-tests/contracts-generator-core-tests.cs:3
- Description: Broken sentences where task references were removed.
- Source: general (round 1)
- Disposition notes: all six named sentences and `R2-2` repaired, plus six similar spots. No
  fragment search hits remain. Verified in round 2.

### M3 — Severity: suggestion — Status: fixed
- File: tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs:18
- Description: Task numbers split across a line break survived in region text.
- Source: general (round 1)
- Disposition notes: the five split numbers and "the 087 lesson" reworded; the round-1 search
  returns nothing. The TWA0054 gap is recorded in Results for the operator. Verified in round 2.

### M4 — Severity: nit — Status: fixed
- File: tests/common/timewarp-testing/session-host-fixture.cs:16
- Description: Design example lost its indentation.
- Source: general (round 1)
- Disposition notes: indentation restored. Verified in round 2.

### M5 — Severity: nit — Status: fixed
- File: kanban/in-progress/562-005-turn-the-comment-rule-on-for-tests/task.md (Checklist)
- Description: Checklist claimed more than the test record.
- Source: general (round 1)
- Disposition notes: item reworded to match `### How to validate`. Verified in round 2.

## New findings

None.

## Observations (not findings)

- Bare task ids (104-009, 104-012, 145-003, 145-008, 248-002/250, "127 precedent") remain in
  region text this task did not otherwise touch. Out of the restatement's scope and not raised
  in round 1; same analyzer gap as the one Results reports. See general.md.
- `sign-in-state-tests.cs:12` starts a sentence in lowercase after "Task 350:" was removed.
  Optional polish.

## Duplicates / conflicts

- None. A single reviewer.

## Gate record

The fix pass changes comments and region text only (no code line in the `tests/` diff).
`### How to validate` records `./bin/dev build` passing with 0 warnings, `ganda repo audit`
passing, and the edited test files left to CI because none is a standalone runfile. That record
covers a region-text-only change. No gates were run by this review.

## Evidence

- `evidence/page-registry-tests.png` (viewed). The signed-out home page: title
  "TimeWarp.Architecture", breadcrumb "Home", nav with Home selected, and the command palette
  open over the welcome card, listing Home (`/`), Sign in (`/Login`), and Site map (`/SiteMap`),
  each tagged "Page", with the keyboard hint row below. The title matches the content, the
  palette sits centered with the Account / Sign in card still visible below, and the
  destinations are the ones an anonymous visitor can open, so it shows what the checklist item
  asks for. The screenshot is unchanged from round 1 and this diff (tests and `.editorconfig`
  only) does not change the page. Copy note, not from this diff and not a finding: the Sign in
  entry's subtitle "Log in: go to /Login" mixes "Log in" with the "Sign in" used by the entry
  title and the page button.
