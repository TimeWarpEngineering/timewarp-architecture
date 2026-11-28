# Round 2 — merged findings
**Date:** 2026-11-29
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: report/analysis.md (F1 New role row and paragraph, F4, Follow-up 1 requirements 5 and 7)
- Re-verified: the New role row says the empty-command baseline is never reset. F1 says only `RoleForm` sequences `ChangeRoute` after a save (checked against every `ChangeRoute(` call site in `source/`). F4 drops the "every successful save assigns a new command" claim. Requirement 7 requires a clean report that still holds when the listener runs, leaves a failed create dirty, and adds a Jaribu save-then-navigate case that allows without a confirm.

### M2 — Severity: nit — Status: fixed
- File: report/analysis.md (Scope, Methodology)
- Re-verified: Scope cites TimeWarp.State.Plus 12.0.0-beta.20 (this branch's pin) and commit `1200f765`. Methodology records that the handler is unchanged from beta.19.

## Issues

No new findings on the fix delta.

## Evidence

No screenshots were listed for this review, and the task has no `evidence/` folder. It is research only and changes no product page, so none were viewed.

## Verification notes

- No gate was re-run. One read-only search was used: `rg -n "ChangeRoute\(" source`, to check the report's new claim that `RoleForm` is the only editor that navigates after a save.
- The fix pass's recorded gates in `task.md` cover the delta (report and kitchen only; `git show --stat be91a56e0` touches no file under `source/` or `tests/`).
- Goal restatement vs task: consistent; no misread.

## Duplicates / conflicts

- None (single reviewer).
