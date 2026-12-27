# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1b95444174b756e9b4b1e653777fa3c408ce445e..7f06675050848d39433c15b596fe9ba15e932a2b
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:424

Violation. Three pages still reset the working copy from a flag in the transactional store, which the task rules out ("A failure flag alone is not enough ... it is rolled back when the request throws"; "Solve this once"). Trigger (produced): the network drops during a save, so the request throws. StateTransactionBehavior swallows the exception and restores the flag from before the action. (a) AuthenticationPage.HandleValidSubmit: SaveFailed is set only in HandleError, so it stays false, and AcceptFromStore(force: true) replaces the edited sign-in policy with the stored one. (b) RoleDetailPage.razor:267 and :286, and PrincipalDetailPage.razor:243 and :274: the LastSet...Succeeded flags are cleared while the request is built. After one successful save, a later save that throws rolls the flag back to true, so the page copies the stored set over the edited permissions, scopes or roles. Impact: the person's edits are lost and the page treats the save as a success. Fix: gate these five handlers on ApiDispatch<...>.Run(...) == ApiOutcome.Succeeded, as the other pages now do, and delete the flags that lose their last reader. Recurrence: add these pages to save-outcome-tests.cs with a thrown request, including a thrown second save after a successful first one.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/form-draft-state/form-draft-session.cs:182

Violation. The task requires that "could not read the session" is not the same as "signed out", but only ApiHandler checks UnavailableAuthenticationState. Trigger (produced): in WebAssembly, GET api/identity/session throws or returns a problem once. (a) FormDraftSession.RestoreAsync reads the session, gets an empty principal id, sees that it differs from the stored PrincipalId, and dispatches DropDraft. The saved draft for that feedback, role, principal or prefill form is deleted. (b) AuthenticationStateListener.HandleUserAuthentication (AuthenticationStateListener.razor:55) receives only the User, so an unavailable read at startup or after NotifySessionChanged runs the signed-out path. That path discards all form drafts and clears profile, credentials and site settings. If a principal was already adopted, it also calls SessionStore.Reset(). Impact: typed work kept for a reload is lost because of one failed read. Fix: in RestoreAsync, return null without dropping the draft when the state is UnavailableAuthenticationState, and leave the restore to be tried again. In the listener, pass the AuthenticationState through and keep the current principal and drafts when it is unavailable. Recurrence: a test that stores a draft, fails the session read, and expects the draft to still be stored, plus a listener test for the same case.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/components/CredentialList.razor:130

Opportunity. SaveRenameAsync sets EditingId = null before it raises OnRename when the person opened the editor themselves. Trigger (produced): rename a passkey on Settings or Passkeys and the server refuses, or the request throws. Impact: the editor closes and the typed nickname is gone. This is the defect the change fixed in AddPasskeyPrompt, for the same RenameCredential action. The component's Design region records the old choice ("A manually opened editor closes on Save; a failure there is reported by the shell region and the user reopens it"), which now contradicts the task rule to close a form only after a success. Fix: have the callers (SettingsPage.RenameAsync and PasskeysPage.RenameAsync) run RenameCredential through ApiDispatch and return the outcome to the list, close the editor only on Succeeded, and update that Design sentence. Recurrence: a refused and a thrown rename case in save-outcome-tests.cs.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.cs:31

Opportunity (deletion). The pages now use ApiOutcome, so these flags have no reader left in the app: FeedbackState.LastReplySucceeded, FeedbackAdminState.LastReplySucceeded and LastNoteSucceeded (read only by feedback-admin-state-tests.cs:127-128), and SiteSettingsState.AiByokModeSaveFailed, AssistantScopeModeSaveFailed and ScopeInstructionsSaveFailed. Impact: two sources for one fact, and the next page can copy the unsafe one. Several Design regions still say the flags drive the page, for example AiPage.razor:23 and :26 ("AssistantNameSaveFailed keeps the draft", "AiByokModeSaveFailed keeps that draft"), feedback-admin-state.cs:13 and feedback-state.reply-as-filer.cs:8. Fix: delete the six flags and their writes, move the two test assertions to the outcome, and correct those Design lines to name ApiOutcome. Keep AssistantNameSaveFailed, AssistantEnabledSaveFailed and the chat-target SaveFailed flags, because the agent-surface refresh handlers still read them.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/700-keep-what-people-typed-and-show-the-error-when-a-save-or-load-fails/work.md:52

Opportunity. The recorded test run does not cover the reach of the change. ApiHandler is the base of every API action, and this change alters its session gate for all of them, adds an error on an unreadable session, and removes the 401 redirect from UpdateProfile. The record lists 8 files (56 tests). It leaves out suites in the same project that use the changed handlers or session provider: features/identity (credential-availability, credential-list-render, sign-in-state, stay-on-page), profiles/profile-state-tests.cs and sign-out-state-tests.cs, admin/principal-state-tests.cs, and application/agent-ask-readiness-tests.cs and assistant-identity-tests.cs. Impact: the checked item "the affected suites pass" is not shown by the record. Fix: run the whole web-spa-integration-tests project after the fix pass and record the command and the counts under How to validate.

## Evidence

- ai-page.png
- feedback-admin-item-page.png
- role-edit-form.png
- roles-list-page.png
- agent-links-page.png
- feedback-item-page.png
- feedback-list-page.png
- add-passkey-prompt.png
- profile-page.png

## Reviewer summary

I reviewed task 700 at 7f0667505, and it needs a fix pass: two bugs and three suggestions are open.

What works: the new save result (`ApiDispatch` / `ApiOutcome`) is sound. Every form the task names now keeps its draft when a save is refused, throws, or is answered No. Commands reach the server even when the session has expired. Expired agent grants say Expired and default to a one-day renewal, and a stored permission the person no longer holds stays selected. The three lists show an error on a failed first load and keep their rows on a failed later load.

Open bugs:
- **M1:** The Authentication, role detail and principal detail pages still decide from flags in the store. Those flags are rolled back when a request throws, so an edit can still be lost while the page treats the save as a success.
- **M2:** Only `ApiHandler` uses the new "session unavailable" state. Saved form drafts are still deleted when the session read fails, because that failure is treated as signed out.

Open suggestions:
- **M3:** Renaming a credential from the list closes the editor before the save result is known.
- **M4:** Six old success and failure flags no longer have a reader in the app.
- **M5:** The recorded test run covers 8 files, although the change touches the base class of every API handler.

I read the code and the recorded results only; I ran no build, tests or audit. I opened all nine screenshots and they match their claims. The three list errors say "Please try again" but offer no retry button; I did not raise that as a finding. The implementer's restatement matches the task, so there is no misread to record. I added a round 1 note to `work.md`.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
