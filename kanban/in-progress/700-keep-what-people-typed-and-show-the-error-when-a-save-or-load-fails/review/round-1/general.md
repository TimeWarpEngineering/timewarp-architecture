# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1b95444174b756e9b4b1e653777fa3c408ce445e..7f06675050848d39433c15b596fe9ba15e932a2b
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:424

Violation. Three pages still reset the working copy from a flag in the transactional store, which the task rules out ("A failure flag alone is not enough ... it is rolled back when the request throws"; "Solve this once"). Trigger (produced): the network drops during a save, so the request throws. StateTransactionBehavior swallows the exception and restores the flag from before the action. (a) AuthenticationPage.HandleValidSubmit: SaveFailed is set only in HandleError, so it stays false, and AcceptFromStore(force: true) replaces the edited sign-in policy with the stored one. (b) RoleDetailPage.razor:267 and :286, and PrincipalDetailPage.razor:243 and :274: the LastSet...Succeeded flags are cleared while the request is built. After one successful save, a later save that throws rolls the flag back to true, so the page copies the stored set over the edited permissions, scopes or roles. Impact: the person's edits are lost and the page treats the save as a success. Fix: gate these five handlers on ApiDispatch<...>.Run(...) == ApiOutcome.Succeeded, as the other pages now do, and delete the flags that lose their last reader. Recurrence: add these pages to save-outcome-tests.cs with a thrown request, including a thrown second save after a successful first one.

### M2 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/application/form-draft-state/form-draft-session.cs:182

Violation. The task requires that "could not read the session" is not the same as "signed out", but only ApiHandler checks UnavailableAuthenticationState. Trigger (produced): in WebAssembly, GET api/identity/session throws or returns a problem once. (a) FormDraftSession.RestoreAsync reads the session, gets an empty principal id, sees that it differs from the stored PrincipalId, and dispatches DropDraft. The saved draft for that feedback, role, principal or prefill form is deleted. (b) AuthenticationStateListener.HandleUserAuthentication (AuthenticationStateListener.razor:55) receives only the User, so an unavailable read at startup or after NotifySessionChanged runs the signed-out path. That path discards all form drafts and clears profile, credentials and site settings. If a principal was already adopted, it also calls SessionStore.Reset(). Impact: typed work kept for a reload is lost because of one failed read. Fix: in RestoreAsync, return null without dropping the draft when the state is UnavailableAuthenticationState, and leave the restore to be tried again. In the listener, pass the AuthenticationState through and keep the current principal and drafts when it is unavailable. Recurrence: a test that stores a draft, fails the session read, and expects the draft to still be stored, plus a listener test for the same case.

### M3 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/identity/components/CredentialList.razor:130

Opportunity. SaveRenameAsync sets EditingId = null before it raises OnRename when the person opened the editor themselves. Trigger (produced): rename a passkey on Settings or Passkeys and the server refuses, or the request throws. Impact: the editor closes and the typed nickname is gone. This is the defect the change fixed in AddPasskeyPrompt, for the same RenameCredential action. The component's Design region records the old choice ("A manually opened editor closes on Save; a failure there is reported by the shell region and the user reopens it"), which now contradicts the task rule to close a form only after a success. Fix: have the callers (SettingsPage.RenameAsync and PasskeysPage.RenameAsync) run RenameCredential through ApiDispatch and return the outcome to the list, close the editor only on Succeeded, and update that Design sentence. Recurrence: a refused and a thrown rename case in save-outcome-tests.cs.

### M4 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.cs:31

Opportunity (deletion). The pages now use ApiOutcome, so these flags have no reader left in the app: FeedbackState.LastReplySucceeded, FeedbackAdminState.LastReplySucceeded and LastNoteSucceeded (read only by feedback-admin-state-tests.cs:127-128), and SiteSettingsState.AiByokModeSaveFailed, AssistantScopeModeSaveFailed and ScopeInstructionsSaveFailed. Impact: two sources for one fact, and the next page can copy the unsafe one. Several Design regions still say the flags drive the page, for example AiPage.razor:23 and :26 ("AssistantNameSaveFailed keeps the draft", "AiByokModeSaveFailed keeps that draft"), feedback-admin-state.cs:13 and feedback-state.reply-as-filer.cs:8. Fix: delete the six flags and their writes, move the two test assertions to the outcome, and correct those Design lines to name ApiOutcome. Keep AssistantNameSaveFailed, AssistantEnabledSaveFailed and the chat-target SaveFailed flags, because the agent-surface refresh handlers still read them.

### M5 — Severity: suggestion — Status: open

- Location: kanban/in-progress/700-keep-what-people-typed-and-show-the-error-when-a-save-or-load-fails/work.md:52

Opportunity. The recorded test run does not cover the reach of the change. ApiHandler is the base of every API action, and this change alters its session gate for all of them, adds an error on an unreadable session, and removes the 401 redirect from UpdateProfile. The record lists 8 files (56 tests). It leaves out suites in the same project that use the changed handlers or session provider: features/identity (credential-availability, credential-list-render, sign-in-state, stay-on-page), profiles/profile-state-tests.cs and sign-out-state-tests.cs, admin/principal-state-tests.cs, and application/agent-ask-readiness-tests.cs and assistant-identity-tests.cs. Impact: the checked item "the affected suites pass" is not shown by the record. Fix: run the whole web-spa-integration-tests project after the fix pass and record the command and the counts under How to validate.

## Reviewer notes

I reviewed the full diff against the task, the implementer's restatement, and the four corrected challenge findings from task 663. I also read the code the change reaches: the handler bases, the session providers, the auth listener, the draft session, the agent-grant server rules, and the other pages that save forms.

The core design holds. The receipt sits outside the transactional store, so a swallowed exception leaves the result as Failed, and the handler takes the receipt on entry so a nested action cannot complete it. Limiting the session gate to queries sends every command to the server. A declined confirmation returns Skipped.

Each form the task names closes or resets only on Succeeded. The grant editor's handling of permissions the person no longer holds matches the server, which accepts them. The three lists separate never loaded from loaded.

The gaps are in reach. Three admin pages still use flags that a thrown request rolls back (M1). The new unavailable-session state is ignored by the draft store and the auth listener, so drafts can still be lost (M2). The credential list closes its rename editor before the result (M3). Six flags are now unread, with Design text that still credits them (M4). The recorded test run is narrower than the change (M5).

I opened all nine screenshots. Page titles match their content, the error bar sits under the breadcrumb, and the typed values are still in the forms. The agent links page shows Expired with the one-day renewal selected. The roles and feedback lists show a load error instead of an empty state. Their copy says "Please try again" without a retry control, which I noted but did not raise. The restatement repeats the task accurately, so there is no misread. I ran no build, tests or audit.
