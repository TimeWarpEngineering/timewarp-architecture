# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 7d8c2ebb2394a3a87d79ca1e8464c2b11dfa59aa..8505603c0248b874daf36886ee818ef22388b408
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/AuthenticationStateListener.razor:97

Violation, fixed. SessionStore.Reset() wiped state that the mounted page and shell load only once. The listener now dispatches FetchSession, LoadShellNav and SyncWebMcp after a principal change. CeremonyCompletedHandler writes IsAuthenticated and the outcome message into the new store after the reset. StayOnPage_Drops_The_Previous_Principals_Data asserts the authenticated status and the 'Authenticated.' message with a delayed session answer, and evidence/authentication-state-listener.png shows both. The LoadShellNav and SyncWebMcp reloads are confirmed by reading only; the test does not assert them.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/sign-in-state/sign-in-state.ceremony-completed-handler.cs:34

Violation, fixed. Registering while signed in lost the nickname prompt. The StayOnPage ceremony now finishes in a PostPipelineNotification handler. It awaits the session read, so the listener resets the store synchronously, and then it writes LastRegisteredCredentialId and the provider label into the new SignInState before the page continues. The test registers as a third principal and expects PendingListRenameCredentialId to be the new credential. evidence/passkeys.png shows the editor open on the new row. The wrong prefill text in that editor is a separate, older defect (M4).

### M3 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-policy-tests.cs:23

Opportunity, fixed. Both_Handlers_Refuse_Unreadable_User_Keys_And_Storage_Failures runs CompleteAgentChat and GetAgentChatConfiguration over the real upstream. It checks the ReplaceYourKey text for a member and an administrator with AdminHint null, and the 503 StorageFailed problem from both handlers. CompleteAsync throws if it is reached, and no chat client is created.

### M4 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/identity/pages/passkeys-page/PasskeysPage.razor:94

Violation. The nickname editor is prefilled with the literal text 'CredentialsState.PendingNicknameDefault' instead of the provider name. CredentialList.PendingRenameDefault is a string parameter, so Razor treats the attribute value without '@' as text. Trigger (produced): register a passkey on /Passkeys and stay on the page, as evidence/passkeys.png shows. SettingsPage.razor:118 has the same line, and adding a passkey there sets the same pending state. Impact: the prompt shows a code identifier, and pressing Save stores it as the passkey's nickname. This predates the task (commit 4ff46167e, task 248-001), but it is in the prompt that M2 restored, whose contract is a prefill with the provider name. Fix: write PendingRenameDefault="@CredentialsState.PendingNicknameDefault" in both PasskeysPage.razor:94 and SettingsPage.razor:118, and retake passkeys.png. Recurrence: a page render test that sets a pending nickname and asserts the input value is the provider label; the current tests check only the state value or pass the parameter directly to CredentialList.

### M5 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/services/passkey-ceremony-client.cs:31

Opportunity. Design regions now contradict the code. passkey-ceremony-client.cs:31-33 says a successful complete notifies the session provider for the StayOnPage developer demo, but StayOnPage is now the case that passes notifySession: false. sign-in-state.sign-in-with-passkey.cs, Design region, still says PasskeyCeremonyClient notifies the provider on success. Trigger (produced): reading either region to learn who resets the store after a ceremony. Impact: a later edit could restore the notification inside the tracked action and bring back the NoElements failure that the fix pass found. Fix: say in both regions that StayOnPage passes notifySession: false and that CeremonyCompletedHandler notifies after tracking ends. Recurrence: none beyond the Design text; the stay-on-page test already fails on a NoElements message.

### M6 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/projects/web-spa/components/NavMenu.razor

Violation. In evidence/authentication-state-listener.png the active 'Passkeys' item is drawn on top of the 'Developer' category. The likely cause, from reading the package script, is FluentUI 5.1.0 FluentNav.razor.js: AnimateExpand uses fill: 'forwards' with a pixel height, so a group that was expanded by click keeps that height when it later gains an item. Trigger (produced): expand Demos, then sign in without a reload as an account that sees one more page in that group. Impact: two menu labels overlap until the page reloads. Fix, if taken up: key each category on its page set so the group element is recreated when its pages change, or report it upstream. Wontfix here: NavMenu already re-read its pages on a sign-in change before this task, the cause is in the library, and it is outside the three privacy findings. File it as a separate task if wanted.

## Reviewer notes

Reviewed the fix delta 073a76da2..8505603c0 against M1, M2 and M3, the task and the goal restatement. Traced the StayOnPage order: the tracked action completes (ActiveActionBehavior 520), the post-pipeline notification runs outside it (510), the session read is awaited, the listener resets the store synchronously on a completed task, and the outcome and credential go into the new store. The path with a return URL still notifies and then does a full page load. A failed session read gives an anonymous principal, and FetchSession then writes the real status. The handler tests cover the refusal text and the 503 at both chat handlers. All three earlier findings are fixed. The recorded results cover the build, the affected suites, the audit and a browser smoke; no gate was re-run and no targeted command was needed.

Screenshots, judged as product pages. chat-target-editor.png: the AI admin page's 'Chat target' section matches its content, the key is hidden, and the help copy is clear. authentication-state-listener.png: the title, session line and success message are right, but two menu labels overlap (M6). passkeys.png: the success message and editor are placed well, but the nickname field shows a code identifier (M4). New findings: M4 (bug, open), M5 (nit, open) and M6 (nit, wontfix).
