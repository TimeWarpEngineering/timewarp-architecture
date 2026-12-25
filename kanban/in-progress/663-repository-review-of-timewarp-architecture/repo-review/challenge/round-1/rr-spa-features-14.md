# RR-spa-features-14 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-14 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims personal SPA state survives a sign-in that skips the sign-out button. I'll read the listener, the sign-out action, and the states it says are left behind.

The listener and sign-out clear different sets. Next I’ll check whether a person change without the sign-out button actually skips the clear, and what those leftover states hold.

RR-spa-features-14 Revise

The two hand-kept lists are real, and an authenticated principal skips the listener's clear. The stated trigger does not leave that memory for the next person. Product passkey sign-in replaces the document.

`LoginPage.razor:64` dispatches `SignInWithPasskey(GetSafeReturnUrl(ReturnUrl))`. `GetSafeReturnUrl` returns `"/"` when the query is empty (`LoginPage.razor:38-43`), so `ReturnPath.Length > 0` and the handler calls `NavigateTo(..., forceLoad: true)` (`sign-in-state.sign-in-with-passkey.cs:72-75`). Create-account, Microsoft 365, and the Entra completions do the same. Task 350 records why: the circuit principal is fixed for its life, and a session-issuing completion starts a new request and circuit (`passkey-ceremony-client.cs:26-33`, `hosted-identity-session-authentication-state-provider-server.cs:24-28`). The new circuit's stores are empty. Sign-out is a browser form POST that unloads the page, with `forceLoad` of `/Login` if that script throws (`profile-state.sign-out.cs:19-30`, `119-128`). Its `Initialize` calls at lines 103-117 are the chrome for the moment before that unload.

A cookie expiry does not call the listener. `NotifySessionChanged` is only the passkey success path and a role edit of the current principal (`passkey-ceremony-client.cs:292-297`, `principal-state.set-principal-roles.cs:72-84`). The cookie lifetime is a 24-hour sliding span (`web-server-authentication.cs:114-115`). The comment at `AuthenticationStateListener.razor:87-90` is the task 293 chat probe, and the product sign-in it describes now force-loads.

The same-circuit replacement is the developer Passkeys page. It is `[Authorize(Policy = DeveloperAccess)]` and dispatches `SignInWithPasskey(StayOnPage)` (`PasskeysPage.razor.cs:8-9`, `PasskeysPage.razor:40`). `StayOnPage` is `""` (`sign-in-state.cs:12-13`, `34`), so the handler publishes the outcome and does not navigate (`sign-in-state.sign-in-with-passkey.cs:71-82`). On WebAssembly, including InteractiveAuto after the switch (`blazor-settings.cs:17`), `GetAuthenticationStateAsync` reads the new cookie and returns an authenticated principal (`identity-session-authentication-state-provider.cs:49-90`). The listener then runs `SessionChanged` for ask references, tags, form suggestions, and form drafts (`AuthenticationStateListener.razor:57-67`) and takes the authenticated branch (`70-75`): fetch profile, credentials, and site settings. It does not clear feedback, agent links, principals, roles, feedback review, or either chat target. An InteractiveServer circuit keeps the principal it started with, so this replacement is the WebAssembly path.

`ListMyFeedback` assigns `Items` and leaves `LastReceiptResponse` and `DraftAttachments` (`feedback-state.list-my-feedback.cs:59-63`, `feedback-state.cs:6-8`). The feedback page renders both (`FeedbackListPage.razor:484-518`). `AiPage.LoadAsync` skips `FetchChatTarget` when `HasSnapshot` is already true (`AiPage.razor:248-250`). List pages that fetch on init replace their rows after a successful response. The server still checks each request.

The Designs that say `Initialize` leaves nothing are about sign-out (`feedback-state.cs:14-15`, `agent-links-state.cs:6-7`, `feedback-admin-state.cs:15`). Sign-out does call `Initialize` for agent links and feedback, then unloads. It never calls `FeedbackAdminState.Initialize()`. A reset shared only by the unauthenticated branch and sign-out does not run on StayOnPage: the new principal is authenticated, and nobody signed out.

Corrected claim: Violation. On the developer Passkeys page under WebAssembly, signing in as a different person stays on the circuit, and feedback, agent links, and the admin caches stay in memory. Trigger: produced. A person with DeveloperAccess is already signed in on an InteractiveAuto or WebAssembly circuit, opens `/Passkeys`, and completes `SignInWithPasskey(StayOnPage)` as someone else. Impact: the listener refetches profile, credentials, and site settings and drops ask references, tags, form suggestions, and form drafts, and it leaves `FeedbackState`, `AgentLinksState`, `PrincipalState`, `RoleState`, `FeedbackAdminState`, `ChatTargetState`, and `UserChatTargetState`. The feedback page still shows the previous receipt and draft file names, because the list load does not clear them, and the AI page does not fetch the chat target again while a snapshot is present. Fix: clear those caches in the principal-id change the listener already dispatches. Recurrence: that same principal-id check.

ORACLE_RESULT: Done

Status: complete
