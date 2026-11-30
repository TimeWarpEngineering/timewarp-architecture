# Round 2 — general
**Date:** 2026-11-30
**Scope reviewed:** delta since round 1: commit bb72ec804 (fix pass) and d566ece53 (evidence only), against round-1 `merged.md` M1 to M4.

## Summary

The fix pass makes `BaseComponent` implement `IAsyncDisposable` with a virtual `DisposeAsync` that calls `TimeWarpStateComponent.Dispose` once. Each edited editor (role, principal, feedback, AI, profile) and `FormPrefillScope` drops its own `@implements IAsyncDisposable`, overrides `DisposeAsync`, and calls `base.DisposeAsync()` in a `finally`, so the early-return path also releases the store subscription. A successful feedback submit resets `Draft.Kind` to Complaint. Both detail pages now use `HashSet.SetEquals`. The tests dispose through the renderer and check the component cancellation source. Risk is low. No new defects found.

## Re-verification of round-1 findings

- **M1 (bug): fixed.** `base-component.cs:36` runs `Dispose()` behind a `StateDisposed` guard. Every overriding `DisposeAsync` awaits `base.DisposeAsync()` in `finally` (AiPage.razor:174, PrincipalDetailPage.razor:123, RoleDetailPage.razor:174, FormPrefillScope.razor:254, FeedbackListPage.razor:153, ProfilePage.razor:124). The dirty key is cleared before the base cancels the component token, so the clear dispatch is not cancelled. Other `BaseComponent` derivatives that override `Dispose()` (MessageBars, AgentAsk, CommandPalette, ChatPage, and others) now reach their override through `BaseComponent.DisposeAsync`, so their cleanup still runs. The components that keep their own `IAsyncDisposable` (NavMenu, Drawer, ColorTokensSample) do not derive from `BaseComponent` (no `@inherits` and no `_Imports.razor` inherit), so nothing hides the new virtual. Tests: `ReleaseComponents()` disposes the renderer, and `ComponentStateDisposal.ShouldHaveReleasedStoreSubscription` asserts the token source was cancelled. `FormPrefillScope` has a new clean-dispose test for the early-return path.
- **M2 (bug): fixed.** FeedbackListPage.razor:354 sets `Draft.Kind = FeedbackKind.Complaint` on a successful submit. `NonComplaintSubmit_Should_LeaveTheFilingClean` submits a BugReport and asserts all four fields are back to the empty draft and the key is clean.
- **M3 (nit): fixed.** Both `SameStrings` helpers are deleted. Role and principal compare with `Baseline.SetEquals(Draft)`.
- **M4 (nit): fixed.** `evidence/profile-leave-dialog.png` shows the leave dialog after typing a personal key, and `evidence/readme.md` now says which state each shot shows.

## Issues

None.

## Gate record

`## Results` records `./bin/dev build` (0 warnings, 0 errors), the five targeted dirty-test files (1, 1, 2, 2, and 4 tests passed, matching the new tests in this delta), and `ganda repo audit` (44 passed, then 10 passed after the evidence-only commit). The record covers the delta. The reviewer ran no gates and no targeted command.
