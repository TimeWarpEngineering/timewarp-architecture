# Round 1 — general
**Date:** 2026-11-29
**Scope reviewed:** branch vs `master`: `report/analysis.md`, `task.md`, `Directory.Packages.props`

## Summary

The task is research only. The branch adds `report/analysis.md` and changes no files under `source/` or `tests/`; `git diff master...HEAD --stat -- source tests` is empty. The report covers all six requirements. Its claims about the code check out: there are six `FormPrefillScope` forms (AiPage ×2, RoleForm, RoleEditForm, AuthenticationPage, ProfilePage). `FormPrefillScope.IsDirty` is snapshot JSON compared with `BaselineJson`. `DialogConfirmationService` uses `PrimaryShortCut ""` and `SecondaryShortCut "Escape"`, and checks the token only before showing the dialog. `TestNavigationManager.NavigateToCore` raises only `LocationChanged`. `Routes.razor` injects `NavigationListener`. TWA0026 is the component side-effect rule. FluentUI is pinned at 5.1.0.

The pin bumps are consistent: all seven State pins moved together, and no stale pin is left. The gates are recorded: build passed, audit passed 43/0/1.

There is one spec defect. Follow-up 1 as written would show a false "unsaved changes" prompt right after a successful role create. There is also one nit.

## Issues

### Issue 1 — Severity: bug
- File: kanban/in-progress/539-research-unsaved-changes-warning-dirty-form-handling-on-navigation/report/analysis.md:42 (F1 "New role" row) and :146-151 (Follow-up 1 requirements)
- Description: `RoleForm` holds `CreateRole.Command Command { get; } = new();`, a get-only property that is never replaced (`source/container-apps/web/projects/web-spa/features/admin/roles/components/RoleForm.razor:26`). After a successful create, `HandleValidSubmit` immediately dispatches `NoSubRouteState.ChangeRoute(RoleDetailPage.GetPageUrl(roleId))` (`RoleForm.razor:32-35`). The model reference never changes, so `FormPrefillScope`'s baseline stays the empty command. Its last report is dirty because the user typed a name. The `UnsavedNavigationListener` specified in Follow-up 1 req 2 therefore sees `AnyDirty == true`. It asks "You have unsaved changes. Leave without saving?" on the save-then-navigate the form itself started, after the data was saved. Follow-up 1 req 5 only treats "a new model reference or `Ready` turning true" as clean, and req 6 has no test for a save that then navigates. The F1 table says the snapshot is "the empty command" but does not note that a successful create never resets it.
- Suggestion: Add a requirement to Follow-up 1 that a form that navigates after a successful save reports clean before it dispatches `ChangeRoute`. For example, `RoleForm` replaces its command or rebaselines the scope on success. Alternatively, `IUnsavedChanges` gets an explicit "saved" clear that the success path calls. Add a Jaribu case to req 6: after a successful save, the form's own route change is not prompted. Note the reset gap in the F1 "New role" row, and say whether any other save path navigates. None found: only `RoleForm` sequences a `ChangeRoute` after its save.
- Status: open

### Issue 2 — Severity: nit
- File: kanban/in-progress/539-research-unsaved-changes-warning-dirty-form-handling-on-navigation/report/analysis.md:15
- Description: Scope cites `RouteState.ChangeRoute (TimeWarp.State.Plus 12.0.0-beta.19)`. The same branch moves the pin to 12.0.0-beta.20. Per the Results, beta.20 changes only comments, so the claim still holds, but the version label is stale against the branch.
- Suggestion: Say beta.20 (the pinned version), or note that the reading was done at beta.19 / commit `1200f765` and that beta.20 does not change `ChangeRoute`.
- Status: open
