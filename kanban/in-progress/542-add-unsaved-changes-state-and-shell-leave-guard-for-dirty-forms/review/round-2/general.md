# Round 2 — general
**Date:** 2026-11-30
**Scope reviewed:** fix commit fa0210f7d (round 1 M1–M4) plus a fresh read of the shell pieces it touches: `UnsavedChangesLeaveDialog.razor`, `UnsavedChangesNavigationLock.razor`, `navigation-prompt-gate.cs`, `unsaved-changes-state.navigation-listener.cs`, `unsaved-changes-state.open-leave-prompt.cs`, `profile-state.sign-out.cs`, `program.cs`, `static-render-host.cs`, `unsaved-changes-state-tests.cs`, `profile-sign-out-dirty-tests.cs`. Evidence screenshots re-opened.

## Summary

The fix pass closes all four round 1 findings. Leave is now a `FluentButton` with `ButtonAppearance.Primary`, and Stay is `Outline` with focus. Only Enter is cancelled, so Tab and Escape still work. Sign-out clears the dirty bits, re-renders the shell lock, and waits on `NavigationPromptGate` until the lock has turned off `beforeunload` before it resets the chrome and sends the form POST. The listener has no test-only fault field. The thrown-prompt test now swaps in an `OpenLeavePrompt` handler that throws. No new defects were found on the fix delta.

## Re-verification of round 1

- **M1 (Leave not primary):** fixed. `UnsavedChangesLeaveDialog.razor:117-128` uses `ButtonAppearance.Primary` / `ButtonAppearance.Outline`, and the Design region matches. `evidence/unsaved-changes-leave-dialog.png` shows Leave filled purple and Stay outlined.
- **M2 (blanket keydown preventDefault):** fixed. An inline `onkeydown` attribute cancels only `event.key==='Enter'`. Blocking keydown suppresses the `keypress` that fluent-button uses to activate, so Enter does nothing and Space still works. Stay has `Autofocus` and gets `FocusAsync()` again after `ShowAsync()`. `### How to validate` records the browser keyboard check: Enter on either button, Tab and Shift+Tab, Escape, and Space.
- **M3 (signed-out chrome after a cancelled beforeunload):** fixed with the trade-off written down. `profile-state.sign-out.cs:87-103` collects the gate wait before `Initialize()`, re-renders the `UnsavedChangesState` subscribers, and awaits the wait. `UnsavedChangesNavigationLock` yields so that `NavigationLock`'s own `OnAfterRenderAsync` can send the disable call first, then calls `NoteApplied(false)`. On WebAssembly that call runs in-process. On Server it goes into the SignalR stream ahead of the sign-out import, so the browser disables the prompt before it POSTs. The `JSException` fallback `NavigateTo(..., forceLoad: true)` now sees a clean registry, so the in-app listener does not ask either. The trade-off (sign-out discards edits without asking, like agent drafts) is in the Design regions and the Goal. `profile-sign-out-dirty-tests.cs` covers the clear and the wait, and `evidence/profile-sign-out.png` shows `/Login` with no prompt.
- **M4 (test-only seam in the listener):** fixed. `FailNextPrompt` / `NextFault` are gone. A rolled-back `OpenLeavePrompt` is treated as a failed open (`navigation-listener.cs:70-76`), which is real product behavior. The test host replaces the registered handler with a throwing subclass. That needed `Handler` unsealed, and the Design region says why.

## Issues

None. Things checked that did not become findings:

- The inline `onkeydown` string is a DOM attribute, not a Blazor delegate. The app sends no Content-Security-Policy (`rg -i "content-security-policy|script-src"` over `source/` is empty), so inline handlers run. A future CSP without `'unsafe-inline'` would quietly drop the Enter block. That is hypothetical today and not raised.
- `NavigationPromptGate.WaitUntilQuietAsync` has no timeout. It waits only after the lock itself has reported `true`, and that same lock re-renders on `ReRenderSubscribers`, so it cannot hang while the circuit is alive.
- The scope's last reported bit is still `true` after sign-out's `Initialize()`. That matters only if the POST fails and the page stays, and the `JSException` path force-loads anyway.
