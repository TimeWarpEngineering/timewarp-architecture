# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 8505603c0248b874daf36886ee818ef22388b408..2e27d7a4c119f2919005fcbd3f14081ae2a65cc1
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/AuthenticationStateListener.razor:97

Violation, fixed in round 2 and unchanged by this delta. SessionStore.Reset() wiped state that the mounted page and shell load only once. The listener now dispatches FetchSession, LoadShellNav and SyncWebMcp after a principal change, and CeremonyCompletedHandler writes the authenticated status and outcome into the new store. The LoadShellNav and SyncWebMcp reloads are confirmed by reading only; no test asserts them.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/sign-in-state/sign-in-state.ceremony-completed-handler.cs:34

Violation, fixed in round 2 and unchanged by this delta. Registering while signed in lost the nickname prompt. The StayOnPage ceremony now finishes in a PostPipelineNotification handler that waits for the session read and store reset, then writes the new credential id and provider label. evidence/passkeys-page.png shows the editor open on the new row.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-policy-tests.cs:23

Opportunity, fixed in round 2 and unchanged by this delta. Both_Handlers_Refuse_Unreadable_User_Keys_And_Storage_Failures runs both chat handlers and checks the replace-your-key text, the 503 StorageFailed problem, and that no chat is sent.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/pages/passkeys-page/PasskeysPage.razor:94

Violation, fixed. The nickname editor was prefilled with the literal text 'CredentialsState.PendingNicknameDefault'. PasskeysPage.razor:94 and SettingsPage.razor:118 now bind PendingRenameDefault="@CredentialsState.PendingNicknameDefault". Prefill_The_New_Passkey_Nickname_With_The_Provider_On_Both_Pages renders both pages with a pending credential and expects the input value 'Test Provider', so it fails if either '@' is removed. evidence/passkeys-page.png and evidence/settings-page.png show the 'Passkey' fallback, which CredentialList uses when the provider label is blank. A search of the SPA's Razor files for the same State-member attribute pattern found no other string parameter with a missing '@'.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/services/passkey-ceremony-client.cs:31

Opportunity, fixed. The Design regions in passkey-ceremony-client.cs and sign-in-state.sign-in-with-passkey.cs now say that StayOnPage passes notifySession: false and that CeremonyCompletedHandler notifies the provider after action tracking ends. This matches the call sites and the handler.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/NavMenu.razor

Violation. After an account switch without a reload, an expanded nav group can keep its old height. evidence/authentication-state-listener.png shows 'Passkeys' drawn over 'Developer', and evidence/passkeys-page.png shows an empty gap below 'Passkeys'. The likely cause, from reading the package script in round 2, is FluentUI 5.1.0 AnimateExpand, which uses fill: 'forwards' with a pixel height. Impact: two menu labels overlap or a gap shows until the page reloads. Fix, if taken up: key each category on its page set so the group element is recreated, or report it upstream. Wontfix here: NavMenu already re-read its pages on a sign-in change before this task, the cause is in the library, and it is outside the three privacy findings. File it as a separate task if wanted.

## Evidence

- chat-target-editor.png
- settings-page.png
- authentication-state-listener.png
- passkeys-page.png

## Reviewer summary

Round 3 review of task 679 at 2e27d7a4c, covering the changes since 8505603c0. No findings are open, and I found nothing new.

- M4 (bug) is fixed. Settings and Passkeys now pass the provider name to the nickname editor instead of a code identifier. A new test renders both pages and checks the input value. Both screenshots show "Passkey", the expected fallback when the browser supplies no provider name.
- M5 (nit) is fixed. The Design text in the passkey client and the sign-in action now matches the code: on the Passkeys demo page, the session provider is notified after action tracking ends.
- M1, M2 and M3 stay fixed. This round's product changes are two Razor bindings and Design comments, so they do not affect those fixes.
- M6 (nit) stays wontfix. The side menu can keep an old group height after an account switch, which overlaps two labels or leaves a gap. The likely cause is FluentUI's expand animation, and it is outside the three privacy findings. It could be filed as a separate task.

I reviewed by reading the code, the recorded results and the four screenshots. I did not run a build, tests or an audit. The recorded results for this fix pass show a build with 0 warnings and 0 errors, both affected test files passing, a Chromium smoke on both pages, and a passing audit.

Remaining risk: no test asserts that the nav width and Ask's page summary reload after an account switch. That rests on code reading from round 2.

The goal restatement matches the task, so there is no misread. The disposition is accepted-exceptions because of M6. I recorded it in work.md and left the file unstaged for the host.
