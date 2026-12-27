# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: c85954e63b642e9fdeb6a69c1331a782279d2da9..a491c0efb685c993889cd0cd80c89b9c48fbf34c
- Round: 4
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

Violation, fixed in round 2. SessionStore.Reset() wiped state that the mounted page and shell load only once. The listener now dispatches FetchSession, LoadShellNav and SyncWebMcp after a principal change, and CeremonyCompletedHandler writes the authenticated status and outcome into the new store. This round's delta changes only how that handler gets the session provider, and the order of read, reset and write is the same. The LoadShellNav and SyncWebMcp reloads are confirmed by reading only; no test asserts them.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/sign-in-state/sign-in-state.ceremony-completed-handler.cs:35

Violation, fixed in round 2. Registering while signed in lost the nickname prompt. The StayOnPage ceremony finishes in a PostPipelineNotification handler that waits for the session read and store reset, then writes the new credential id and provider label. After this round's delta the handler resolves AuthenticationStateProvider with GetRequiredService inside FinishAsync, so a successful ceremony still notifies the provider first and a missing provider still throws.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-policy-tests.cs:23

Opportunity, fixed in round 2 and unchanged by this delta. Both_Handlers_Refuse_Unreadable_User_Keys_And_Storage_Failures runs both chat handlers and checks the replace-your-key text, the 503 StorageFailed problem, and that no chat is sent.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/pages/passkeys-page/PasskeysPage.razor:94

Violation, fixed in round 3 and unchanged by this delta. The nickname editor was prefilled with the literal text 'CredentialsState.PendingNicknameDefault'. Both pages now bind the value with '@', and a render test expects 'Test Provider' in the input on each page. evidence/passkeys-page.png and evidence/settings-page.png show the 'Passkey' fallback.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/services/passkey-ceremony-client.cs:31

Opportunity, fixed in round 3 and unchanged by this delta. The Design regions in passkey-ceremony-client.cs and sign-in-state.sign-in-with-passkey.cs say that StayOnPage passes notifySession: false and that CeremonyCompletedHandler notifies the provider after action tracking ends. That still matches the code.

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

Round 4 review of task 679 at a491c0efb, covering the changes since round 3 (2e27d7a4c). No findings are open and I found nothing new.

**What changed:** one product file, `sign-in-state.ceremony-completed-handler.cs`. Every action constructs this handler. It used to require a session provider at construction, so 18 SPA tests failed in CI run 52138979733 because their hosts have no provider. It now looks the provider up only after a passkey ceremony that stays on the page has succeeded. It still fails loudly if the provider is missing at that point. The session read, store reset and success message keep their order, so the earlier fixes hold.

**What I checked:**
- **CI failures:** I matched all 18 failed tests to the five test files rerun in fix pass 4. The other integration suites passed in that CI run.
- **Recorded results:** the build has 0 warnings and 0 errors, 41 tests passed including the 18, and the audit passed. I did not run a build, tests or an audit myself.
- **Screenshots:** I opened all four. They predate this fix, which changes nothing visible on success.

**Earlier findings:** M1 to M5 stay fixed. M6, a side menu height glitch after an account switch, stays wontfix because it is outside the three privacy findings. The disposition is accepted-exceptions.

**Before merging:**
- CI has not run on this fix. The only run on the branch is the failed one, on 58467e2b9.
- GitHub reports PR 901 as conflicting, which probably explains why no new run started. The pushed commit, 929c22e08, conflicts with master only in this task's `work.md`. The local tip a491c0efb merged cleanly with master in a trial merge, so pushing the tip should clear it. Then wait for green CI.

**Remaining risk:** no test asserts that the nav width and Ask's page summary reload after an account switch.

The goal restatement matches the task, so there is no misread. I recorded round 4 and the disposition in `work.md` and left it unstaged for the host.
