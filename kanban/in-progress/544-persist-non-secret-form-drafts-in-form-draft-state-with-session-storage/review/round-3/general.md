# Round 3 — general
**Date:** 2026-11-30
**Scope reviewed:** delta since round 2, `cbc9eb4a4..5b6c416e9`. This covers the new `DraftRenderPass`, its call sites in `FormPrefillScope`, `RoleDetailPage`, `PrincipalDetailPage`, and `FeedbackListPage`, the `PrincipalIdOf` constant, the `MemorySessionStorage.OnWrite` hook, the overlap test, and the recaptured evidence.

## Summary

The fix pass replaces the drop-on-overlap guard with `DraftRenderPass`. If a pass is already running, an overlapping after-render sets a rerun flag and returns. The running pass loops until no rerun was requested. M6 is fixed this way. The loop ends: a restore calls `StateHasChanged` once per stamp; `FormDraftSession.NoteAsync` returns without a dispatch for the same JSON; a clean drop happens only while a draft is stored; and the dirty dispatch fires only on a flip. So the reruns that a pass's own renders cause stop after one extra pass. `OverlappingRender_Should_KeepTheDirtyBitAndTheDraft` holds the clean drop's session write, edits during the hold, and asserts the final dirty bit and the stored draft. It would fail under the old guard. M7 is fixed by using the provider constant. One Design sentence describes a case that cannot happen. It is recorded below as a nit.

## Re-verified prior findings

- M6 (bug): fixed. `draft-render-pass.cs:30` loops while `Queued`. All four call sites use it. In `FormPrefillScope` and `FeedbackListPage`, a queued call returns before the offer and paste code, and the running pass reaches that code after its last loop, so nothing is skipped. The test covers `FormPrefillScope`. The pages share the same helper.
- M7 (nit): fixed. `ask-reference-state.session-changed.cs:40` uses `IdentitySessionAuthenticationStateProvider.PrincipalIdClaimType`. Results records `ask-reference-tests` 9/9.

## Issues

### Issue 1 — Severity: nit
- File: source/container-apps/web/projects/web-spa/features/application/form-draft-state/draft-render-pass.cs:13
- Description: The Design region says "The flag can also be set after the loop has already decided to stop; StateHasChanged then schedules the pass the loop missed." All calls stay on the renderer dispatcher, which the same region says. Between the `while (Queued && !disposed())` check and `finally`, nothing awaits, so no render can set the flag there. The `finally` branch sees `Queued` only when `pass` throws, or after disposal, and after disposal it does not render. The code is harmless. The sentence names the wrong reason for that branch.
- Suggestion: Reword it as: "If the pass throws after a rerun was requested, StateHasChanged asks for that pass again." Or remove the branch.
- Status: open
