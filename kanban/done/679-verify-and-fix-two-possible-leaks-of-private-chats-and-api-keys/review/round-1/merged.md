# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c85954e63b642e9fdeb6a69c1331a782279d2da9..7d8c2ebb2394a3a87d79ca1e8464c2b11dfa59aa
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/AuthenticationStateListener.razor:62

Violation. SessionStore.Reset() also wipes state that the still-mounted page and shell load only once, and nothing reloads it. Trigger (produced): signed in as A on /Passkeys, press 'Sign in with a passkey' and sign in as B (StayOnPage). NotifySessionChanged starts the session read, the handler sets SignInState.IsAuthenticated = true and publishes 'Authenticated.', then the listener resets the store. Impact: SignInState.IsAuthenticated returns to null, and only PasskeysPage.OnInitializedAsync calls FetchSession, so the page shows 'Session: checking...' until a reload while B is signed in. The 'Authenticated.' outcome in NotificationState is dropped. ApplicationState.HasShellNavChoice is lost, because TimeWarpPage calls LoadShellNav only on first render, so a saved rail choice falls back to the breakpoint default. AgentSurfaceState.PageSurfaceJson stays null until the next navigation, because WebMcpAgentSurface calls SyncWebMcp only on first render and on navigation. Fix: after the reset, bring the mounted UI back to a loaded state. Either remount the routed page and shell when the principal changes (for example a @key on the principal id), or have the listener re-dispatch the once-only loads (FetchSession, LoadShellNav, SyncWebMcp) when changed is true. Keep the new principal's sign-in outcome visible. Recurrence: extend StayOnPage_Drops_The_Previous_Principals_Data to assert SignInState.IsAuthenticated is true and the outcome message is present after the switch, ideally with PasskeysPage rendered and the session answer delayed as it is over HTTP.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/pages/passkeys-page/PasskeysPage.razor:36

Violation. The new store reset breaks the nickname prompt after 'Register a passkey' when someone is already signed in. Trigger (produced): signed in as A on /Passkeys, press 'Register a passkey'. CreateAccountWithPasskey mints a new principal, so the listener sees a changed principal and resets the store while RegisterPasskey is still running its follow-ups. Impact: every ordering loses the prompt. If the reset lands first, LastRegisteredCredentialId is null and the method returns. If it lands during FetchCredentials, that state's lifetime token is cancelled, the action throws OperationCanceledException and SetPendingNickname never runs. If it lands afterwards, PendingNicknameCredentialId is wiped. The PasskeysPage Design region and task 248-001 require the prompt on the new row. Fix: treat the ceremony result as the new principal's data. For example, carry LastRegisteredCredentialId and its label across the reset and set the pending nickname after the listener's own FetchCredentials, or make the page's follow-ups wait for the principal change to finish. Recurrence: a test that registers with StayOnPage while signed in as another principal and expects PendingListRenameCredentialId to be the new credential.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/agent-chat/complete-agent-chat/complete-agent-chat-handler-application.cs:71

Opportunity. The required user-visible behaviour is not tested above the resolver. The task requires that the turn is refused with the replace-your-key message, and that a storage failure is reported as 503 StorageFailed with the chat not sent. The new tests check only ResolvedChatTarget flags and GetStatusAsync. No test references AiByokCopy.ReplaceYourKey or the upstream StorageSharedProblemDetails, and the fake upstreams in complete-agent-chat-tests.cs and get-agent-chat-configuration-tests.cs inherit the interface defaults (null and false). Trigger: a later edit drops the '?? NotConfigured' branch here, the early return in GetAgentChatConfiguration, or the NeedsReplacement branch in AiChatUpstream.MissingKeyDetail. Impact: Ask would again show the generic setup text or a wrong status, and every test would still pass. Fix: add handler tests for CompleteAgentChat and GetAgentChatConfiguration covering both cases. Expect 503 StorageFailed with zero CompleteAsync calls, and the ReplaceYourKey text for a member as well as an administrator, with AdminHint null. Recurrence: those tests.

## Evidence

- chat-target-editor.png
- authentication-state-listener.png
- admin-ai.png
- profile.png

## Reviewer summary

Round 1 review of task 679 at 7d8c2ebb2. All three privacy leaks are closed in the code.

What holds up:
- The resolver uses the site key only when the user has no saved row. An unreadable row or a storage failure stops before the site read.
- The API key field is a solid gray box in captures with the eye on or off.
- A change of signed-in person resets the whole store, releases the Ask agent and drops the transcript, so new store states are covered automatically.

What needs a fix pass:
- M1 (bug): the full reset also wipes state the mounted page loaded only once. After signing in as a second person on Passkeys, the session line goes back to "checking..." and stays there. The "Authenticated." message, the saved nav width and Ask's page summary are lost too.
- M2 (bug): registering a passkey while already signed in creates a new account, so the reset also wipes the pending nickname. The nickname prompt no longer appears.
- M3 (suggestion): the tests stop at the resolver. Nothing checks the 503 or the "Replace it on Profile" message at the chat turn or configuration handlers.

I found these by reading the code, including the TimeWarp.State store source in its local checkout (12.0.0-beta.27; this repo pins beta.26). I did not run a build, tests or an audit, and did not reproduce M1 or M2 in a browser. The recorded results cover the build, the 37 affected tests and the audit. They also say the account switch was exercised only in the renderer test, which does not check the page after the switch.

The goal restatement matches the task. I added a round 1 note to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
