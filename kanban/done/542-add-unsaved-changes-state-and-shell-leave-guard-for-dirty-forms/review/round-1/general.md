# Round 1 — general
**Date:** 2026-11-29
**Scope reviewed:** branch vs master: `UnsavedChangesState` and its four action sets, `LeavePromptSessions`, `NavigationListener`, `UnsavedChangesNavigationLock.razor`, `UnsavedChangesLeaveDialog.razor`, `Routes.razor`, `FormPrefillScope.razor`, `RoleForm.razor`, `program.cs`, `state-json-context.cs`, the three new Jaribu test files and `LockingTestNavigationManager`, the task `## Results` record, and the evidence screenshots.

## Summary

The store, the listener, the store-flag dialog, flip-only reporting in `FormPrefillScope`, and the `RoleForm` B2 fix match the task and the restatement. The cancellation path is sound. `LeavePromptSessions` ids keep a late answer or a cancelled first prompt from closing a newer one, and the listener calls `PreventNavigation()` on every fault path. The Jaribu coverage matches the requirement list. The problems are in the dialog markup. The raw `fluent-button` uses v2 appearance names, so Leave does not render as the primary button (the screenshot shows two identical outline buttons). An unconditional `@onkeydown:preventDefault` on both buttons swallows every key, not just Enter, and nothing in `## Results` records a check of the keyboard rules (Enter, Escape). The new external-navigation lock also leaves sign-out half done when the person picks the browser's "stay" option.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/application/components/UnsavedChangesLeaveDialog.razor:102
- Description: The task asks for "primary button `Leave`, secondary button `Stay`". The raw `<fluent-button>` elements use `appearance="accent"` and `appearance="neutral"`. Those are Fluent web components v2 names. FluentUI Blazor v5 ships web components v3, which knows `primary`, `outline`, `subtle`, and `transparent`. The repo's own raw button on `CounterPage.razor:40` uses `appearance="primary"`. In `evidence/unsaved-changes-leave-dialog.png`, Leave and Stay render as identical default buttons, so the dialog has no primary action. The Design region ("Leave is the primary button (accent). Stay is the secondary button (neutral).") repeats the wrong names.
- Suggestion: Use `appearance="primary"` for Leave and the default or `outline` for Stay, or use `FluentButton` with `ButtonAppearance.Primary`. Update the Design region. Re-shoot `unsaved-changes-leave-dialog.png`.
- Status: open

### Issue 2 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/application/components/UnsavedChangesLeaveDialog.razor:105
- Description: `@onkeydown:preventDefault="true"` is unconditional, so it cancels every keydown on the focused button, not only Enter. Tab and Shift+Tab are blocked, so a keyboard user cannot move focus from Leave to Stay. Escape is also likely affected. Browsers drop a `<dialog>` close request when the Escape keydown is cancelled, and focus starts on a button: modal focus goes to the first focusable element, Leave. Escape then would not reach the `Closing` → Stay path the Design region describes. That breaks the "Escape stays" requirement. Initial focus on Leave also means Space leaves at once. `## Results` / `### How to validate` records no check of Enter, Escape, or Tab, and the Jaribu tests do not touch the markup, so the keyboard requirements are unverified. (Not run: a browser check would need a live AppHost. This is a code-reading finding.)
- Suggestion: Drop the blanket `preventDefault`. Either give initial focus to Stay (`autofocus` on Stay), so Enter on the default button means Stay and never confirms, or handle Enter in a scoped JS keydown listener that cancels only `Enter`. Let Escape reach the dialog. Add one browser pass to `### How to validate` that records Enter (no leave), Escape (stays, dialog gone, still on the page), and Tab (focus moves between the buttons).
- Status: open

### Issue 3 — Severity: suggestion
- File: source/container-apps/web/projects/web-spa/features/profiles/profile-state/profile-state.sign-out.cs:84
- Description: This change adds the first `ConfirmExternalNavigation` lock. Sign-out resets Profile, Authorization, Credentials, AgentLinks, Feedback, and FormSuggestion state, then form-POSTs through `SignOutJsModule`. With a dirty form the browser now asks before unload. If the person cancels that prompt, the POST never happens: the session cookie is still valid, but the shell shows signed-out chrome. `evidence/profile-sign-out.png` shows that state (blank avatar, Admin gone, "Account"). The page stays on `/Profile` with the dirty "Night watch" name. Nothing restores the profile until a reload. Before this change sign-out had no prompt, so this half-signed-out state is new.
- Suggestion: Sign-out already discards agent drafts (`FormSuggestionState.Initialize()`), so it can discard dirty bits the same way and make sure the lock has re-rendered before the JS step. Another option is to ask first: route sign-out through the in-app leave question before resetting any state. If this is accepted as is, write down the trade-off in the sign-out Design region and in `### How to validate`.
- Status: open

### Issue 4 — Severity: nit
- File: source/container-apps/web/projects/web-spa/features/application/unsaved-changes-state/unsaved-changes-state.navigation-listener.cs:51
- Description: `FailNextPrompt` / `NextFault` is a product-code seam that only the Jaribu test reaches (by reflection). The throw it injects is not a real failure of the prompt path (for example `OpenLeavePrompt` or `CancelLeavePrompt` throwing), so the test proves the catch block and not a real fault source. The shipped listener carries test-only state.
- Suggestion: Fault a real collaborator instead. Register a throwing pipeline behavior or handler for `OpenLeavePromptActionSet.Action` in the test host, and remove the seam. If the seam stays, say in its Design region why a real fault could not be used.
- Status: open
