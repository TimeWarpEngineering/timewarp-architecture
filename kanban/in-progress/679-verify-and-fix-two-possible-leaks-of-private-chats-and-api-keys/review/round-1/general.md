# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: c85954e63b642e9fdeb6a69c1331a782279d2da9..7d8c2ebb2394a3a87d79ca1e8464c2b11dfa59aa
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/identity/AuthenticationStateListener.razor:62

Violation. SessionStore.Reset() also wipes state that the still-mounted page and shell load only once, and nothing reloads it. Trigger (produced): signed in as A on /Passkeys, press 'Sign in with a passkey' and sign in as B (StayOnPage). NotifySessionChanged starts the session read, the handler sets SignInState.IsAuthenticated = true and publishes 'Authenticated.', then the listener resets the store. Impact: SignInState.IsAuthenticated returns to null, and only PasskeysPage.OnInitializedAsync calls FetchSession, so the page shows 'Session: checking...' until a reload while B is signed in. The 'Authenticated.' outcome in NotificationState is dropped. ApplicationState.HasShellNavChoice is lost, because TimeWarpPage calls LoadShellNav only on first render, so a saved rail choice falls back to the breakpoint default. AgentSurfaceState.PageSurfaceJson stays null until the next navigation, because WebMcpAgentSurface calls SyncWebMcp only on first render and on navigation. Fix: after the reset, bring the mounted UI back to a loaded state. Either remount the routed page and shell when the principal changes (for example a @key on the principal id), or have the listener re-dispatch the once-only loads (FetchSession, LoadShellNav, SyncWebMcp) when changed is true. Keep the new principal's sign-in outcome visible. Recurrence: extend StayOnPage_Drops_The_Previous_Principals_Data to assert SignInState.IsAuthenticated is true and the outcome message is present after the switch, ideally with PasskeysPage rendered and the session answer delayed as it is over HTTP.

### M2 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/identity/pages/passkeys-page/PasskeysPage.razor:36

Violation. The new store reset breaks the nickname prompt after 'Register a passkey' when someone is already signed in. Trigger (produced): signed in as A on /Passkeys, press 'Register a passkey'. CreateAccountWithPasskey mints a new principal, so the listener sees a changed principal and resets the store while RegisterPasskey is still running its follow-ups. Impact: every ordering loses the prompt. If the reset lands first, LastRegisteredCredentialId is null and the method returns. If it lands during FetchCredentials, that state's lifetime token is cancelled, the action throws OperationCanceledException and SetPendingNickname never runs. If it lands afterwards, PendingNicknameCredentialId is wiped. The PasskeysPage Design region and task 248-001 require the prompt on the new row. Fix: treat the ceremony result as the new principal's data. For example, carry LastRegisteredCredentialId and its label across the reset and set the pending nickname after the listener's own FetchCredentials, or make the page's follow-ups wait for the principal change to finish. Recurrence: a test that registers with StayOnPage while signed in as another principal and expects PendingListRenameCredentialId to be the new credential.

### M3 — Severity: suggestion — Status: open

- Location: source/container-apps/web/features/agent-chat/complete-agent-chat/complete-agent-chat-handler-application.cs:71

Opportunity. The required user-visible behaviour is not tested above the resolver. The task requires that the turn is refused with the replace-your-key message, and that a storage failure is reported as 503 StorageFailed with the chat not sent. The new tests check only ResolvedChatTarget flags and GetStatusAsync. No test references AiByokCopy.ReplaceYourKey or the upstream StorageSharedProblemDetails, and the fake upstreams in complete-agent-chat-tests.cs and get-agent-chat-configuration-tests.cs inherit the interface defaults (null and false). Trigger: a later edit drops the '?? NotConfigured' branch here, the early return in GetAgentChatConfiguration, or the NeedsReplacement branch in AiChatUpstream.MissingKeyDetail. Impact: Ask would again show the generic setup text or a wrong status, and every test would still pass. Fix: add handler tests for CompleteAgentChat and GetAgentChatConfiguration covering both cases. Expect 503 StorageFailed with zero CompleteAsync calls, and the ReplaceYourKey text for a member as well as an administrator, with AdminHint null. Recurrence: those tests.

## Reviewer notes

Reviewed the full product diff against the task and the goal restatement, which match.

RR-authz-02: traced UserChatTarget.ReadAsync, ChatTargetResolver, AiChatUpstream, the CompleteAgentChat, GetAgentChatConfiguration and ListUserChatTargetModels handlers, and the EF and unavailable secret stores. Missing row, unreadable row and storage failure are now distinct. The site store is read only when the user has no row. Off mode and the host key are unchanged. Required still refuses, now with the more specific replace-your-key message or the 503. The fix is correct, but its turn-level and configuration-level results are untested (M3).

RR-spa-core-03: data-no-capture sits on the FluentTextInput, and screenshot.ts replaces any element with that attribute by a solid box before cloning its children or shadow content. The browser test decodes real PNG pixels with the eye on and off. A search of the other fields and of the agent-link prompt modal found no other full credential on screen.

RR-spa-features-14: read the TimeWarp.State store source. Reset removes every live state and cancels its lifetime, so future store states cannot be forgotten. The Ask agent and transcript, which live outside the store, are released too. First sign-in and a same-person refresh do not reset. The leak is closed, but the reset also removes state the mounted page never reloads (M1) and the result of a registration still in progress (M2).

Screenshots: the Admin AI page's title, placement and copy fit the shared editor, and the key is hidden. The Passkeys page's title, session line and credential list are consistent for one signed-in person. No screenshot shows that page after an account switch, which is where M1 appears.

The recorded results cover the build, the 37 affected tests and the audit. No gates were re-run and no targeted command was used.
