# Round 1 — merged findings
**Date:** 2026-11-29
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: kanban/in-progress/539-research-unsaved-changes-warning-dirty-form-handling-on-navigation/report/analysis.md:42, :146-151
- Description: As specified, Follow-up 1's guard prompts falsely after a successful role create. `RoleForm`'s `CreateRole.Command` is get-only and never replaced (`RoleForm.razor:26`), and `HandleValidSubmit` dispatches `ChangeRoute` to the new role's page right after `CreateRole` succeeds (`RoleForm.razor:32-35`). `FormPrefillScope`'s baseline stays the empty command, so the form is still reported dirty, and the listener asks "Leave without saving?" for data that was just saved. Req 5 clears dirty only on a new model reference or `Ready`, and req 6 has no test for a save followed by navigation.
- Suggestion: Add a Follow-up 1 requirement: a form that navigates after a successful save reports clean first, either by replacing or rebaselining the model or through an explicit clear on `IUnsavedChanges`. Add a Jaribu case for it. Note in the F1 "New role" row that the baseline is never reset. Only `RoleForm` sequences a `ChangeRoute` after a save today.
- Source: general
- Disposition notes: Fixed in the fix pass. F1's New role row says the get-only command's empty baseline is never reset, and that `RoleForm` is the only editor that sequences `ChangeRoute` after a save. F4 no longer says every successful save assigns a new command. Follow-up 1 requirement 5 points at requirement 7. Requirement 7 requires a clean report that is still true when the listener runs (replace or rebaseline the model, or clear the key so the scope does not report dirty again), leaves a failed create dirty, and adds a Jaribu case: successful save then navigation allows without a confirm.

### M2 — Severity: nit — Status: fixed
- File: kanban/in-progress/539-research-unsaved-changes-warning-dirty-form-handling-on-navigation/report/analysis.md:15
- Description: Scope labels `RouteState.ChangeRoute` as TimeWarp.State.Plus 12.0.0-beta.19. This branch pins beta.20.
- Suggestion: Cite beta.20, or say the reading was done at beta.19 / `1200f765` and that beta.20 does not change `ChangeRoute`.
- Source: general
- Disposition notes: Fixed in the fix pass. Scope cites TimeWarp.State.Plus 12.0.0-beta.20 (this branch's pin). Methodology records that the handler read at `1200f765` is the beta.20 text and is unchanged from 12.0.0-beta.19. Checked with `git diff v12.0.0-beta.19 v12.0.0-beta.20` on `route-state.change-route.cs` (empty). beta.20's other delta is Purpose comments in the JS modules.

## Evidence

No screenshots were listed for this review. The task is research only and records "No product code, no running app, no screenshots." No files exist under `evidence/`, so none were viewed.

## Verification notes

- No gate was re-run. No targeted command was needed. M1 rests on reading `RoleForm.razor` and `FormPrefillScope.razor` (`OnParametersSet` rebaselines only on a new `Model` reference or `Ready`).
- Implementer-recorded gates cover the change: `./bin/dev build` 0/0 after each pin, and `ganda repo audit` 43 passed / 0 failed / 1 warning (`vscode-window-icon`) after the final State pins. No test files changed.
- No implementation code: `git diff master...HEAD --stat -- source tests` is empty, and `NavigationLock`, `RegisterLocationChangingHandler`, and `beforeunload` do not appear under `source/` or `tests/`.
- Goal restatement vs task: consistent; no misread.

## Duplicates / conflicts

- None (single reviewer).
