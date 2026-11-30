# Round 3 — merged findings
**Date:** 2026-11-30
**Sources:** general
**Scope:** delta since round 2 (`cbc9eb4a4..5b6c416e9`)

## Counts

Final status across all rounds:

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 2 | 1 |

## Issues

### M1–M5 — Status: fixed
- Fixed in round 1's fix pass (`1223d6cce`, `cbc9eb4a4`). Round 2 re-verified them. See `review/round-2/merged.md`.

### M6 — Severity: bug — Status: fixed
- File: FormPrefillScope.razor, RoleDetailPage.razor, PrincipalDetailPage.razor, FeedbackListPage.razor, draft-render-pass.cs
- Description: An after-render that overlapped an awaiting pass was dropped, so an edit could stay unnoted while the dirty bit stayed clean.
- Disposition notes: Fixed in `5b6c416e9`. `DraftRenderPass` reruns the pass instead of dropping the overlapping render. The reruns stop because the restore, the note, the clean drop, and the dirty flip are each idempotent. Test: `OverlappingRender_Should_KeepTheDirtyBitAndTheDraft`. Results records form-prefill-scope-dirty 5/5.

### M7 — Severity: nit — Status: fixed
- File: ask-reference-state.session-changed.cs:40
- Disposition notes: Fixed in `5b6c416e9`. It now uses `IdentitySessionAuthenticationStateProvider.PrincipalIdClaimType`.

### M8 — Severity: nit — Status: wontfix
- File: source/container-apps/web/projects/web-spa/features/application/form-draft-state/draft-render-pass.cs:13
- Description: A Design sentence says the rerun flag can be set after the loop decides to stop. On the renderer dispatcher, nothing awaits between the `while` check and `finally`, so that cannot happen. The `finally` render runs only when `pass` throws after a rerun was requested.
- Suggestion: Reword the sentence to name the exception path, or remove the branch.
- Source: general
- Disposition notes: wontfix. Decided by the review oracle (round 3). The sentence is a comment and does not change behavior. The branch it describes is harmless. A fix pass and a fourth review round for one comment sentence would cost more than the defect. Any later edit to `draft-render-pass.cs` should reword the sentence.

## Duplicates / conflicts

- None. One reviewer.

## Goal check

- The restatement adds the round-2 fix: an overlapping after-render runs again, and the principal id comes from the provider constant. It matches the task and the round-2 findings, so there is no misread.
- The Results record covers the delta: `dev build` 0/0, form-prefill-scope-dirty 5/5 (includes the overlap test), the role, principal, and feedback dirty tests, ask-reference 9/9, form-draft-state 12/12, and `ganda repo audit` exit 0. The page-level overlap is not tested on its own. All four pages share `DraftRenderPass`, and the `FormPrefillScope` test exercises it, so this is not a finding.
- No targeted command was run. No build, test, audit, or hook was run.

## Evidence

I opened each file listed below and judged it as a product page.

- `evidence/principal-detail-page.png`: `/Admin/Principals/{id}`. The title "Principal" matches the Status, Profile, Roles, and Approved agent scopes cards. The breadcrumb and "Back to principals" are placed correctly. The Status card shows the roles as Member and Administrator, and the Roles card has Developer checked as well, so the restored draft is visibly unsaved. Save sits under the checkboxes. The copy is fine.
- `evidence/role-edit-form.png`: `/Admin/Roles/{id}`. The H1 "Administrator" matches the role. The intro copy explains grouping and the protected core. The Role section has Name and Description with Cancel and Save, and the greyed `admin.*` tree starts below. The card heading repeats "Administrator" under the H1. That predates this change.
- `evidence/role-detail-page.png`: the same route scrolled to the permission tree. The H1 is off screen, so I judged the title from `role-edit-form.png` (same route). `developer.*` is indeterminate with `developer.access` checked, which is the restored draft. The protected `admin.*` entries are greyed. The role form's Save sits directly above the tree, which predates this change (noted in round 2).
- `evidence/form-prefill-scope.png`: `/Profile`. The title "Profile" matches the form: display name Member, an empty optional email, and Preferences below. "Profile" appears three times (H1, card, section), which predates this change.
- `evidence/feedback-list-page.png`: `/Feedback`. The title "Feedback" matches the "File feedback" card. Kind is Complaint and the Title shows "Draft filing", the restored draft. The copy is clear.
- `evidence/authentication-state-listener.png`: `/`. The title "TimeWarp.Architecture" matches the home shell: Welcome, Built with, and Signed in as Member with Settings and Admin links. The listener renders nothing, as its Design region says. This shot was captured in an earlier session, so its avatar differs from the other shots. That is not a defect.

All shots come from this branch. I found no layout or copy defect that this change introduced.
