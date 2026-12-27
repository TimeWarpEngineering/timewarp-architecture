# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 8505603c0248b874daf36886ee818ef22388b408..2e27d7a4c119f2919005fcbd3f14081ae2a65cc1
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/AuthenticationStateListener.razor:97

Violation, fixed in round 2 and unchanged by this delta. SessionStore.Reset() wiped state that the mounted page and shell load only once. The listener now dispatches FetchSession, LoadShellNav and SyncWebMcp after a principal change, and CeremonyCompletedHandler writes the authenticated status and outcome into the new store. The LoadShellNav and SyncWebMcp reloads are confirmed by reading only; no test asserts them.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/sign-in-state/sign-in-state.ceremony-completed-handler.cs:34

Violation, fixed in round 2 and unchanged by this delta. Registering while signed in lost the nickname prompt. The StayOnPage ceremony now finishes in a PostPipelineNotification handler that waits for the session read and store reset, then writes the new credential id and provider label. evidence/passkeys-page.png shows the editor open on the new row.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-policy-tests.cs:23

Opportunity, fixed in round 2 and unchanged by this delta. Both_Handlers_Refuse_Unreadable_User_Keys_And_Storage_Failures runs both chat handlers and checks the replace-your-key text, the 503 StorageFailed problem, and that no chat is sent.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/pages/passkeys-page/PasskeysPage.razor:94

Violation, fixed. The nickname editor was prefilled with the literal text 'CredentialsState.PendingNicknameDefault'. PasskeysPage.razor:94 and SettingsPage.razor:118 now bind PendingRenameDefault="@CredentialsState.PendingNicknameDefault". Prefill_The_New_Passkey_Nickname_With_The_Provider_On_Both_Pages renders both pages with a pending credential and expects the input value 'Test Provider', so it fails if either '@' is removed. evidence/passkeys-page.png and evidence/settings-page.png show the 'Passkey' fallback, which CredentialList uses when the provider label is blank. A search of the SPA's Razor files for the same State-member attribute pattern found no other string parameter with a missing '@'.

### M5 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/services/passkey-ceremony-client.cs:31

Opportunity, fixed. The Design regions in passkey-ceremony-client.cs and sign-in-state.sign-in-with-passkey.cs now say that StayOnPage passes notifySession: false and that CeremonyCompletedHandler notifies the provider after action tracking ends. This matches the call sites and the handler.

### M6 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/projects/web-spa/components/NavMenu.razor

Violation. After an account switch without a reload, an expanded nav group can keep its old height. evidence/authentication-state-listener.png shows 'Passkeys' drawn over 'Developer', and evidence/passkeys-page.png shows an empty gap below 'Passkeys'. The likely cause, from reading the package script in round 2, is FluentUI 5.1.0 AnimateExpand, which uses fill: 'forwards' with a pixel height. Impact: two menu labels overlap or a gap shows until the page reloads. Fix, if taken up: key each category on its page set so the group element is recreated, or report it upstream. Wontfix here: NavMenu already re-read its pages on a sign-in change before this task, the cause is in the library, and it is outside the three privacy findings. File it as a separate task if wanted.

## Reviewer notes

Reviewed the fix delta 8505603c0..2e27d7a4c against M4 and M5, the task and the goal restatement. The product change is two Razor bindings and two Design regions; the rest is one render test, renamed screenshots and kitchen notes. Both bindings now pass the state value, and CredentialList falls back to 'Passkey' when the label is blank. The new test renders both pages through the real CredentialList and would fail on the old literal. The Design text matches the notifySession arguments at the sign-in and create-account call sites and the behavior of CeremonyCompletedHandler. The create-account Design region does not contradict it. The recorded results cover the build, both affected test files, a Chromium smoke and the audit. No gate was re-run and no targeted command was needed. No new findings.

Screenshots, judged as product pages. chat-target-editor.png: the 'Chat target' section matches its content, the key is hidden and the help copy is clear. settings-page.png: the title, the 'Passkey created.' message and the nickname editor on the new row are right, with Save and Cancel beside the field. authentication-state-listener.png: the title, session line and success message are right, but two menu labels overlap (M6). passkeys-page.png: the success message and the prefilled editor are right, and the small gap in the menu has the same likely cause as M6.
