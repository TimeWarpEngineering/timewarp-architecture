# Round 3 — general
**Date:** 2026-11-30
**Scope reviewed:** the whole branch `task/543-report-dirty-state-from-role-principal-feedback` against its merge base with `master` (1904 insertions, 92 deletions; effort 3 by diff). Commits after round 2 (450107301 to b9f4704ce) change only `task.md` and `review/`. There was no product change after d566ece53.

## Summary

Each editor in the task wires the dirty bit. Role detail and principal detail each keep two set baselines, compared with `SetEquals`. The feedback filing draft is compared with the empty complaint draft, and attachment rows do not count. The two API-key fields send only a boolean. The flip rule lives in `FormDirtyFlip`. Each page dispatches from `OnAfterRenderAsync` after an `IsInteractive` check, never from `BuildRenderTree`. `DisposeAsync` clears the keys, then calls `BaseComponent.DisposeAsync` in `finally`. That hook calls `TimeWarpStateComponent.Dispose` once. The implementer's restatement matches the task. Round 1 and round 2 findings (M1 to M4) stay fixed. This round found no new issues.

## Checks made on the full diff

- `BaseComponent` now implements `IAsyncDisposable`, so Blazor disposes every subclass through `DisposeAsync`. The existing `Dispose` overrides (MessageBars, WebMcpAgentSurface, AgentAsk, AskAnswerBar, AskSendButton, CommandPalette, ChatPage, AuthenticationStateListener) are `override` of the virtual `TimeWarpStateComponent.Dispose`, so the base hook still reaches them. The components with their own `DisposeAsync` or `Dispose` that are not overrides (NavMenu, Drawer, ColorTokensSample, FilterBar, ClaimList) do not inherit `BaseComponent`, and no `_Imports.razor` sets `@inherits`. Nothing hides the new member.
- Role and principal: the baselines are recopied only in `Copy*FromSnapshot` / `CopyRoleDraft` / `CopyScopeDraft`. Each save handler recopies only the set it saved (RoleDetailPage.razor:190 and :209, PrincipalDetailPage.razor:152 and :183). A null snapshot leaves `*BaselineReady` false, so the page reports clean.
- Feedback: `FeedbackFilingDirty.IsDirty` covers kind, title, body, and email copy. A successful submit resets kind to Complaint (FeedbackListPage.razor:354). The existing `NoteComposer` and paste-handle cleanup still runs inside the new `try`.
- API keys: `UnsavedChangesState` gets only `KeyFor(typeof(...SetXaiApiKeyActionSet.Action))` / `KeyFor(typeof(...SetUserXaiApiKeyActionSet.Action))` and a boolean. The key string stays in the page-local command.
- Form keys: each key is `KeyFor` of a different submit action, so none collides with the `FormPrefillScope` keys on the same pages (UpdateAssistantName, UpdateProfile).
- Tests: the disposal tests go through the renderer (`((IAsyncDisposable)Renderer).DisposeAsync()`) and assert the component cancellation source was cancelled. No assertion from the base branch was loosened. The one edit to `form-prefill-scope-dirty-tests.cs` swaps a direct `scope.DisposeAsync()` for renderer disposal and adds a clean-dispose case.

## Issues

None.

## Gate record

`## Results` records `./bin/dev build` (0 warnings, 0 errors), the five targeted dirty-test files passing, and `ganda repo audit` passing. There was no product change after those runs, so the record still covers the branch. The reviewer ran no gate and no targeted command.
