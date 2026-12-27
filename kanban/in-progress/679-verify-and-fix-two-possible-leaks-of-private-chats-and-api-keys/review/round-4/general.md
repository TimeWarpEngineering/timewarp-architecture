# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: c85954e63b642e9fdeb6a69c1331a782279d2da9..a491c0efb685c993889cd0cd80c89b9c48fbf34c
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/AuthenticationStateListener.razor:97

Violation, fixed in round 2. SessionStore.Reset() wiped state that the mounted page and shell load only once. The listener now dispatches FetchSession, LoadShellNav and SyncWebMcp after a principal change, and CeremonyCompletedHandler writes the authenticated status and outcome into the new store. This round's delta changes only how that handler gets the session provider, and the order of read, reset and write is the same. The LoadShellNav and SyncWebMcp reloads are confirmed by reading only; no test asserts them.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/sign-in-state/sign-in-state.ceremony-completed-handler.cs:35

Violation, fixed in round 2. Registering while signed in lost the nickname prompt. The StayOnPage ceremony finishes in a PostPipelineNotification handler that waits for the session read and store reset, then writes the new credential id and provider label. After this round's delta the handler resolves AuthenticationStateProvider with GetRequiredService inside FinishAsync, so a successful ceremony still notifies the provider first and a missing provider still throws.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-policy-tests.cs:23

Opportunity, fixed in round 2 and unchanged by this delta. Both_Handlers_Refuse_Unreadable_User_Keys_And_Storage_Failures runs both chat handlers and checks the replace-your-key text, the 503 StorageFailed problem, and that no chat is sent.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/pages/passkeys-page/PasskeysPage.razor:94

Violation, fixed in round 3 and unchanged by this delta. The nickname editor was prefilled with the literal text 'CredentialsState.PendingNicknameDefault'. Both pages now bind the value with '@', and a render test expects 'Test Provider' in the input on each page. evidence/passkeys-page.png and evidence/settings-page.png show the 'Passkey' fallback.

### M5 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/services/passkey-ceremony-client.cs:31

Opportunity, fixed in round 3 and unchanged by this delta. The Design regions in passkey-ceremony-client.cs and sign-in-state.sign-in-with-passkey.cs say that StayOnPage passes notifySession: false and that CeremonyCompletedHandler notifies the provider after action tracking ends. That still matches the code.

### M6 — Severity: nit — Status: wontfix

- Location: source/container-apps/web/projects/web-spa/components/NavMenu.razor

Violation. After an account switch without a reload, an expanded nav group can keep its old height. evidence/authentication-state-listener.png shows 'Passkeys' drawn over 'Developer', and evidence/passkeys-page.png shows an empty gap below 'Passkeys'. The likely cause, from reading the package script in round 2, is FluentUI 5.1.0 AnimateExpand, which uses fill: 'forwards' with a pixel height. Impact: two menu labels overlap or a gap shows until the page reloads. Fix, if taken up: key each category on its page set so the group element is recreated, or report it upstream. Wontfix here: NavMenu already re-read its pages on a sign-in change before this task, the cause is in the library, and it is outside the three privacy findings. File it as a separate task if wanted.

## Reviewer notes

Reviewed the delta 2e27d7a4c..a491c0efb. The only product change is in sign-in-state.ceremony-completed-handler.cs: the constructor takes IServiceProvider instead of AuthenticationStateProvider, and FinishAsync calls GetRequiredService<AuthenticationStateProvider>() after a StayOnPage ceremony response is present.

Cause: PostPipelineNotification is published for every action, so the handler was constructed on every dispatch. The CI log shows 'Unable to resolve service for type AuthenticationStateProvider while attempting to activate CeremonyCompletedHandler'. The fix addresses that cause. It does not add a fake provider to the tests or weaken any test, and it keeps a required lookup where the provider is needed. The new Design line describes the behavior correctly. Other SPA code, such as ProfileState sign-out and AuthenticationStateListener, already takes IServiceProvider for the same kind of lookup.

Coverage: all 18 failed tests are in profile-state, role-state-contract-actions, counter-js-dispatch, track-event-behavior and clear-chat-target-confirmation. The recorded fix pass 4 run includes those five files plus the sign-in-state and stay-on-page tests, 41 passed in total. The recorded build is clean and the audit passed. I ran no gates and no targeted test command.

Screenshots: titles, placement and copy fit the content on all four pages. The API key field is hidden on the chat target editor, and the nickname editors show 'Passkey'. The only visual defect is the known menu overlap and gap in M6.

The goal restatement matches the task. Conclusion: no new findings and none open. CI still has to run on the fix, and PR 901 shows a work.md conflict at the pushed commit that a trial merge of the local tip does not have.
