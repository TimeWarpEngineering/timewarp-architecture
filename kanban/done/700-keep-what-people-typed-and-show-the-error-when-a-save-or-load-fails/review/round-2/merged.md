# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 7f06675050848d39433c15b596fe9ba15e932a2b..9faf2bdebf6a4c7cc16dbf803a90c24a76210573
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 1 | 0 |
| suggestion | 1 | 3 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:423

Violation, resolved. The Authentication, role detail and principal detail pages reset the working copy from a store flag that is rolled back when a request throws. All five handlers now continue only on ApiDispatch<...>.Run(...) == ApiOutcome.Succeeded, and the SaveFailed and LastSet...Succeeded flags are deleted. save-outcome-tests.cs covers the authentication policy, and a failed second save after a successful first one for role permissions, role scopes, principal roles and principal scopes.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:119

Violation, partly fixed. A stored form draft is still deleted when the session cannot be read. The listener now keeps the adopted principal and the drafts, and FormDraftSession.RestoreAsync (form-draft-session.cs:185) returns null without dropping. But null also means 'nothing to restore', and every caller treats it that way: it marks the restore as done and then calls NoteAsync with the untouched form. NoteAsync sees draftJson equal to baselineJson, finds a stored draft, and dispatches DropDraft. Callers: FeedbackListPage.razor:109-119, FormPrefillScope.razor:262-287, RoleDetailPage.razor:185-212, PrincipalDetailPage.razor:138-176. Trigger (produced): type feedback, reload the page, and have the GET api/identity/session call made by RestoreAsync fail once. The stored FormDraftState.PrincipalId is not empty, so NoteAsync does not stop early. Impact: the typed text is deleted from session storage and is never offered again, which is the loss round 1 reported. The new test Retry_Draft_Restore_After_Unavailable_Session calls RestoreAsync twice directly and never calls NoteAsync, so it passes. Found by reading the code; not run. Fix: make a deferred restore distinct from 'no draft', for example a closed result (Restored, None, Deferred). On Deferred, callers must not set FilingDraftRestored, RestoredStamp or the Applied...Epoch, and must not note a clean form, so the restore is tried again later. Another option is for FormDraftSession to remember the deferred form key and refuse the clean drop until a restore has been decided. Make sure something triggers the retry, such as the next render or AuthenticationStateChanged, and that a late restore does not overwrite text typed in the meantime. Recurrence: a test that renders FeedbackListPage and one FormPrefillScope form with a stored draft and a failed session read, expects the draft to still be stored after the render pass, and expects it restored once the read works.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/components/CredentialList.razor:128

Opportunity, resolved. A manually opened rename editor closed before the save result was known. OnRename now returns an ApiOutcome, SettingsPage and PasskeysPage run RenameCredential through ApiDispatch, and the editor closes only on Succeeded. The Design sentence is updated and Keep_Manual_Nickname covers a refused and a thrown rename.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.cs:31

Opportunity, resolved. The six flags without a reader are deleted with their writes, the test assertions use ApiOutcome, and the Design lines named in round 1 are corrected. A search finds no remaining use of them. Two similar stale lines that round 1 did not name are listed as M7.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/700-keep-what-people-typed-and-show-the-error-when-a-save-or-load-fails/work.md:86

Opportunity, resolved. How to validate now records ./bin/dev test --project web-spa-integration-tests --no-build with 816 of 816 passed, 0 failures and 0 skipped, after a build with 0 warnings and 0 errors.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/AuthenticationStateListener.razor:57

Opportunity. The new early return for an unavailable session also skips FetchOfferedSignInMethods and LoadChatConfiguration, which ran on every path before this fix. Neither depends on the principal. The listener's own comment says offered methods are public and are read signed in or out. The Design region of agent-surface-state.load-chat-configuration.cs says the listener dispatches it at startup and on every authentication change, and that the server's status is the answer. Trigger (produced): GET api/identity/session fails once at startup. Impact: until the next authentication change, Ask stays at readiness Unknown, for which AgentAsk.razor:615-654 shows no notice or retry. PasskeyOffered stays null, so the required-passkey block in TimeWarpPage.razor:138 stays off unless a page such as Settings or Login loads the methods itself. Fix: on an unavailable session skip only the work that depends on the principal (reset, adopt, fetch or clear), and still run the two public loads. Recurrence: extend the listener test to expect both requests after an unavailable read.

### M7 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/ai/chat-target-state/chat-target-state.set-chat-target.cs:7

Opportunity (stale Design text). This file and features/profiles/user-chat-target-state/user-chat-target-state.set-user-chat-target.cs:7 still say 'SaveFailed keeps the page from clearing the masked input after a problem'. AiPage.razor:484 and ProfilePage.razor:171 now decide that from ApiOutcome, and SaveFailed is read only by the agent-surface refresh handler. Impact: the note points the next author at the flag this task moved the pages away from. Fix: say that the page clears the key only on ApiOutcome.Succeeded and that SaveFailed gates the chat readiness refresh.

## Evidence

- ai-page.png
- feedback-admin-item-page.png
- principal-detail-page.png
- role-edit-form.png
- role-detail-page.png
- roles-list-page.png
- authentication-page.png
- agent-links-page.png
- settings-page.png
- feedback-item-page.png
- feedback-list-page.png
- passkeys-page.png
- add-passkey-prompt.png
- profile-page.png

## Reviewer summary

I reviewed the round 1 fixes for task 700 at 9faf2bdeb. It needs one more fix pass: one bug, one suggestion and one nit are open.

Fixed since round 1:
- **M1:** The Authentication, role detail and principal detail pages now reset only after the save itself reports success.
- **M3:** Renaming a credential keeps the editor and the typed name open until the save succeeds.
- **M4:** The six unused flags are gone, along with the policy and membership flags.
- **M5:** The record now shows the whole web-spa-integration-tests project passing, 816 of 816.

Still open:
- **M2 (bug):** A saved form draft is still deleted when the session cannot be read. The restore method now leaves the draft alone, but all four callers then treat the restore as finished and report the untouched form as clean, which deletes the draft. The new test calls the restore method directly, so it misses this.
- **M6 (suggestion):** When the session read fails at startup, the listener now also skips two loads that do not depend on it: the offered sign-in methods and the Ask chat check. The code's own notes say both should run anyway.
- **M7 (nit):** Two Design notes still say SaveFailed protects the pasted key. The pages now use the save result.

I read the code and the recorded results only; I ran no build, tests or audit. M2 comes from reading the code path, not from running it. I opened all 14 screenshots. Each title matches its content, the error shows at the top on the 13 failure pages, and the edits are still there. The restatement still matches the task, so there is no misread to record. I added a round 2 note to work.md.

## Reviewer detail

fix pass needed for open findings M2, M6, M7
