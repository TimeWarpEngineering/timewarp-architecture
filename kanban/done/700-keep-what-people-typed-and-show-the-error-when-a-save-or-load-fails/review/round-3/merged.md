# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 9faf2bdebf6a4c7cc16dbf803a90c24a76210573..d2bd8d3051ec80ea0f44930345dc6866f5911101
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 1 | 4 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:423

Violation, resolved in round 2. The Authentication, role detail and principal detail pages reset the working copy from a store flag that is rolled back when a request throws. The handlers now continue only on ApiOutcome.Succeeded. The role and principal save handlers still do so after fix pass 3.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:109

Violation, resolved. A stored form draft was deleted when the session could not be read. FormDraftSession.RestoreAsync now returns (Deferred, Draft), so a deferred restore is distinct from no draft. FeedbackListPage, FormPrefillScope, RoleDetailPage and PrincipalDetailPage do not mark the restore as done and do not call NoteAsync while it is deferred, so the clean drop cannot run. The next render retries. A late restore is applied only when the form still equals its baseline, so newer edits stay. The three new cases in save-outcome-tests.cs drive the after-render pass on the feedback page and the profile form.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/components/CredentialList.razor:128

Opportunity, resolved in round 2. A manually opened rename editor closed before the save result was known. It now closes only on ApiOutcome.Succeeded. Fix pass 3 did not touch it.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.cs:31

Opportunity, resolved in round 2. The save flags without a reader were deleted with their writes. The SaveFailed flags that remain are read by the agent-surface refresh handlers.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/700-keep-what-people-typed-and-show-the-error-when-a-save-or-load-fails/work.md:86

Opportunity, resolved in round 2 for the code of fix pass 2. The record shows ./bin/dev test --project web-spa-integration-tests --no-build passing 816 of 816. That run predates fix pass 3, which M8 covers.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/AuthenticationStateListener.razor:55

Opportunity, resolved. The early return for an unavailable session also skipped two loads that do not depend on the principal. The principal work moved to ApplyPrincipalAsync, which is skipped only when the session is unavailable. FetchOfferedSignInMethods and LoadChatConfiguration run on every path again. The listener test now expects both requests after an unavailable read, and the adopted principal and drafts stay.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/ai/chat-target-state/chat-target-state.set-chat-target.cs:7

Opportunity, resolved. Both key editor Design notes now say that the page clears the key only on ApiOutcome.Succeeded and that SaveFailed gates the chat readiness refresh. That matches agent-surface-state.chat-target-refresh-handler.cs.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/700-keep-what-people-typed-and-show-the-error-when-a-save-or-load-fails/work.md:108

Opportunity (the recorded result does not cover the change). Trigger (produced): fix pass 3 (4a869cd40) changed the restore and note path in form-draft-session.cs, FormPrefillScope.razor, FeedbackListPage.razor, RoleDetailPage.razor and PrincipalDetailPage.razor. The Round 2 fixes record lists only base/save-outcome-tests.cs, 25 of 25. The full project run of 816 was made before this commit, and the host verify step runs only the audit. Impact: the suites that prove normal restore, paused saves and dirty bits have no recorded run on the changed code, although the checklist says the affected suites pass. The role and principal pages have no recorded test run at all after their restore blocks were rewritten, because the new outage tests cover only the feedback and profile forms. I read the form-prefill-scope, role and principal dirty suites. They use a fixed signed-in principal, so I expect them to pass, but I did not run them. Fix: run ./bin/dev test --project web-spa-integration-tests --no-build after a build and record the counts under Round 2 fixes. At minimum run application/form-draft-state-tests.cs, application/form-prefill-scope-dirty-tests.cs, admin/roles/role-detail-dirty-tests.cs, admin/principals/principal-detail-dirty-tests.cs, feedback/feedback-list-dirty-tests.cs and profiles/profile-page-prefill-tests.cs. Recurrence: record the project run again after each fix pass that changes product code.

## Evidence

- ai-page.png
- feedback-admin-item-page.png
- principal-detail-page.png
- role-edit-form.png
- role-detail-page.png
- roles-list-page.png
- authentication-page.png
- agent-links-page.png
- profile-page.png
- settings-page.png
- feedback-item-page.png
- feedback-list-page.png
- add-passkey-prompt.png
- passkeys-page.png

## Reviewer summary

I reviewed fix pass 3 for task 700 at d2bd8d305. The code is right and all seven earlier findings are fixed. One suggestion is open, about the test record rather than the code.

Fixed this round:
- **M2:** a saved form draft now survives a failed session read. All four callers leave the draft in storage, try again on the next render, and do not overwrite anything typed in the meantime.
- **M6:** the sign-in methods and the Ask chat check load again when the session cannot be read.
- **M7:** both key editor notes now describe what the pages do.

Still open:
- **M8 (suggestion):** fix pass 3 changed the draft restore code in five files, but the record shows only save-outcome-tests.cs (25 of 25) run afterwards. The full project run (816 of 816) was made before that change. The existing draft, role, principal, feedback and profile suites cover the changed code and need a recorded run. The new outage tests cover only the feedback and profile forms.

I read the code and the recorded results. I ran no build, tests or audit. The older draft suites I read use a fixed signed-in user, so I expect them to pass. The host verify step ran only the audit.

I opened all 14 screenshots. Titles match their content, the edits are still there, and the error shows on the 13 failure pages. The agent links page shows the expired grant instead.

One limit remains: if the session stays unreadable until the person starts typing, the new text replaces the older saved draft. That follows the rule that newer edits win, so I did not raise it.

The restatement still matches the task, so there is no misread to record. I added a round 3 note to work.md.

## Reviewer detail

fix pass needed for open findings M8
