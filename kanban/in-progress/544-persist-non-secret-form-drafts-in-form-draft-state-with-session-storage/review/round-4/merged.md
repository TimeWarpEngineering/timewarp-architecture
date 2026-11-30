# Round 4 — merged findings
**Date:** 2026-11-30
**Sources:** general
**Scope:** full product diff against the merge base with `master`. The delta since round 3 (`5b6c416e9..df5cf4cfd`) is kitchen files only.

## Counts

Final status across all rounds:

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 2 | 1 |

## Issues

### M1–M5 — Status: fixed
- Fixed in round 1's fix pass. Re-verified in round 2. Unchanged since. See `review/round-2/merged.md`.

### M6 — Severity: bug — Status: fixed
- Fixed in `5b6c416e9` (`DraftRenderPass`). Re-verified in round 3. Unchanged since.

### M7 — Severity: nit — Status: fixed
- Fixed in `5b6c416e9`. Re-verified in round 3. Unchanged since.

### M8 — Severity: nit — Status: wontfix
- File: source/container-apps/web/projects/web-spa/features/application/form-draft-state/draft-render-pass.cs:13
- Disposition notes: wontfix, as decided in round 3. Comment only; behavior is correct. Reword it on the next edit to that file.

No new findings this round.

## Duplicates / conflicts

- None. One reviewer.

## Goal check

- The restatement matches the task: a dedicated non-contract `FormDraftState` in session storage, the post-processor and JSON context wired, sign-out awaiting the clear action before the POST, a clear on principal change, a pause and a flush before the leave question, a restore that checks the principal and the baseline and leaves the form dirty, a drop when the baseline moved, API-key forms excluded, and the `tw-blazor` note. The record-id key and the overlapping after-render are additions from review rounds 1 and 2. No misread.
- Results cover the change: `dev build` 0/0, the five touched dirty or draft test files plus `ask-reference-tests` all passing, and `ganda repo audit` exit 0. `dev template-smoke` and `dev lint-skills` are checked on the Requirements and Checklist but have no line of their own in `### How to validate`. The skill edit is one sentence, and CI runs both gates. That is not a finding.
- No targeted command was run. No build, test, audit, or hook was run.

## Evidence

I opened each file below and judged it as a product page.

- `evidence/principal-detail-page.png`: `/Admin/Principals/{id}`. The title "Principal" matches the Status, Profile, Roles, and Approved agent scopes cards. The breadcrumb and "Back to principals" sit under the title. The Status card lists Member and Administrator, and the Roles card also has Developer checked, so the restored draft shows as unsaved next to the server value. Save sits under the checkboxes. The copy is clear.
- `evidence/role-edit-form.png`: `/Admin/Roles/{id}`. The H1 "Administrator" matches the role being edited. The intro explains prefix grouping and the protected core. Name and Description sit above Cancel and Save, and the greyed `admin.*` tree starts below. The card heading repeats "Administrator" under the H1. That was there before this change.
- `evidence/role-detail-page.png`: the same route, scrolled to the permission tree. I judged the title from `role-edit-form.png`. `developer.*` is indeterminate with `developer.access` checked, which is the restored draft. The protected `admin.*` rows are greyed. The role form's Save sits right above the tree, so it can read as saving the tree. That was there before this change (round 2).
- `evidence/form-prefill-scope.png`: `/Profile`. The title "Profile" matches the form: display name Member, an empty optional email, then Preferences. "Profile" appears as the H1, the card title, and the section title. That was there before this change.
- `evidence/feedback-list-page.png`: `/Feedback`. The title "Feedback" matches the "File feedback" card. Kind is Complaint and Title shows "Draft filing", the restored draft. The copy is clear.
- `evidence/authentication-state-listener.png`: `/`. The title "TimeWarp.Architecture" matches the home shell: Welcome, Built with, and Signed in as Member with Settings and Admin links. The listener renders nothing. This shot comes from the other principal, so its avatar differs.

Observation, not a finding: `evidence/readme.md` lists `form-prefill-scope.png` and `role-edit-form.png` under principal `01a22b95…`. `## Results` says both were recaptured for `01a22b57…`, and the avatar in `form-prefill-scope.png` matches the `01a22b57…` shots. The readme line is stale. It does not change what the screenshots show.

I found no layout or copy defect that this change introduced.
