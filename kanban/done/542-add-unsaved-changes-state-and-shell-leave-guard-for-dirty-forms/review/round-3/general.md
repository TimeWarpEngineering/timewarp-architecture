# Round 3 — general
**Date:** 2026-11-30
**Scope reviewed:** branch head a6629060c vs `master`. Since round 2 (95bd675ec), only kitchen files changed: `task.md` (e82186a8d links the four other evidence shots in Results, and 216338ffd records "no product change" from the extra implement pass) and the round 2 review files. Product files got a second full read: `unsaved-changes-state.cs` and its four action files, `unsaved-changes-state.navigation-listener.cs`, `leave-prompt-sessions.cs`, `navigation-prompt-gate.cs`, `UnsavedChangesLeaveDialog.razor`, `UnsavedChangesNavigationLock.razor`, `FormPrefillScope.razor`, `RoleForm.razor`, `profile-state.sign-out.cs`, `Routes.razor`, `program.cs`, and the test host change. All five listed evidence shots were opened.

## Summary

No product code changed after round 2, so the round 1 fixes (M1–M4) still hold. The second read found no new product defect. The goal restatement still matches the task. One record gap: the round 1 fix pass rewrote `### How to validate`, and that rewrite dropped the passing runs for `form-prefill-scope-dirty-tests.cs` (3), `role-form-save-navigation-tests.cs` (2), `role-form-prefill-tests.cs` (2), and `state-json-context-tests.cs` (1). Those runs are still in git history (c0a96882a). The fix pass did not touch the product code or tests behind them.

## Issues

### Issue 1 — Severity: nit
- File: kanban/in-progress/542-add-unsaved-changes-state-and-shell-leave-guard-for-dirty-forms/task.md:105
- Description: `### How to validate` lists only `./bin/dev build`, `unsaved-changes-state-tests.cs` (6), `profile-sign-out-dirty-tests.cs` (2), and the audit. The acceptance line also needs "the scope's dirty lifecycle, and the role save". Those suites were recorded as passing in c0a96882a/35358b1ad, and fa0210f7d removed them from the record. That commit changed neither `FormPrefillScope.razor`, `RoleForm.razor`, nor either test file. Its only test-host change is one more `AddScoped<NavigationPromptGate>()` in `static-render-host.cs`, and it adds `NavigationPromptGate` to `program.cs` the same way. So the risk is low, but the live record no longer shows that part of the acceptance.
- Suggestion: Put the pre-fix runs back in Results, labelled with the commit they ran on. CI runs the whole integration suite before the host merges.
- Status: open (merged as M5. Fixed in the kitchen record, see merged.md.)

## Checked, not raised

- **Second navigation while the question is up (B3).** Blazor cancels the previous `LocationChangingContext` token before it calls the handlers for the new navigation. The `Register` callback runs synchronously inside `Cancel()`, so `Abandon(old id)` finishes before `Begin` hands out the new id. The old wait cannot be left hanging when `Begin` replaces `slot.Active`. The late `CancelLeavePrompt(old id)` sees `LeavePromptId` set to the new id and does nothing.
- **Token already cancelled between the open check and `Register`.** `Register` on a cancelled token runs the callback at once, so `Answer` returns null and the listener cancels the prompt and calls `PreventNavigation`.
- **RoleForm key.** `FormKey` is `KeyFor(typeof(RoleState.CreateRoleActionSet.Action))`, the same `TSubmit` as the `FormPrefillScope` at `RoleForm.razor:50`. The scope's later dispose sends `SetFormDirty(false)`, which the handler ignores because the bit is already clear.
- **Leave then unmount.** The dialog's `Closing` → Stay path checks `LeavePromptOpen` first, so unmounting after Leave sends no second answer.
- **Static `ConditionalWeakTable` keyed by `IStore`.** It keeps one slot per circuit under Server and Auto, and the slot goes away with the store.

## Plan alignment

`## Goal (implementer restatement)` matches `## Description` and `## Requirements`. The "Review fix" paragraph and its sign-out trade-off were accepted in round 2. No misread.
