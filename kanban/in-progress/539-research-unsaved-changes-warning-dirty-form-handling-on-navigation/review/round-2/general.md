# Round 2 — general
**Date:** 2026-11-29
**Scope reviewed:** the fix-pass delta, commit `be91a56e0` (`report/analysis.md` and `task.md`). Round 1's own artifacts in that commit were not re-reviewed.

## Summary

The fix pass changes only the report and the kitchen. M1: F1's New role row now says the get-only `CreateRole.Command` keeps the empty baseline after a successful create. A new F1 paragraph says `RoleForm` is the only editor that runs `ChangeRoute` after a save. F4 no longer says every save assigns a new command. Follow-up 1 adds requirement 7, a clean report that still holds when the listener runs, a failed create staying dirty, and a Jaribu save-then-navigate case. Requirement 5 points at requirement 7. M2: scope and methodology cite TimeWarp.State.Plus 12.0.0-beta.20 and say the `ChangeRoute` handler is unchanged from beta.19. Both are fixed. No new defects in the delta.

## Verification

- `RoleForm.razor:26` `CreateRole.Command Command { get; } = new();` and `:32-35` (`ChangeRoute` after `LastCreatedRoleId` changes) match the report's new text.
- `rg -n "ChangeRoute\(" source` lists every call site. The only one inside a save handler is `RoleForm.razor:35`. The calls in `Profile.razor` are menu handlers, and `LoginPage`/`TodoItemFormContainer` are not editors in the F1 table. The claim that only `RoleForm` navigates after a save holds.
- The fix pass's recorded gates (`task.md` `### Gates`) cover the change: `./bin/dev build` 0/0, no test files touched, and `ganda repo audit` reused for the tree plus the kanban-reading checks re-run (exit 0). No gate was re-run here.
- `## Goal (implementer restatement)` is unchanged and still matches the task. The two new Acceptance bullets record the round-1 fixes and are not a misread.

## Issues

None.
