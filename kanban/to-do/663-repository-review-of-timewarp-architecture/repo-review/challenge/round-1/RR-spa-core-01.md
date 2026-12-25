# RR-spa-core-01 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-core-01 against the review standard, the finding text, and the cited code. Reading those sources first.

The finding says an expired or unreadable session drops a person's action with no message. I'll check that path in the handler and the session provider.

RR-spa-core-01 Revise

The drop is real on the cited provider. The impact is wrong for Save, and for a reply after one that already succeeded: those pages treat the skip as success.

Trigger. Nineteen handlers pass `AuthenticationStateProvider` into `ApiHandler`, so `RequiresAuthentication` is true and line 59 returns before `GetRequest`, `HandleSuccess`, and `HandleError`. `IdentitySessionAuthenticationStateProvider.GetAuthenticationStateAsync` calls `GET api/identity/session` with no cache. A throw hits the empty catch at line 92. A problem result and `IsAuthenticated: false` never enter that catch; both fall through to the anonymous principal at line 96. The method does not notify the cascade, so the shell stays signed in. The cookie is a 24-hour sliding ticket (`web-server-authentication.cs:114-115`). An inactive principal is rejected in `OnValidatePrincipal`. That is a produced WASM trigger: `InteractiveWebAssembly`, and `InteractiveAuto` after the switch. It is not the InteractiveServer circuit. `HostedIdentitySessionAuthenticationStateProvider` returns the circuit user when that user is authenticated (`hosted-identity-session-authentication-state-provider-server.cs:47-52`) and does not read the session. The write is then sent, and a dead ticket becomes the 401 bar.

Impact. Nothing publishes a problem or a success toast. Feedback submit really leaves the form with no receipt (`FeedbackListPage.razor:392-400`). Save does not do nothing. `SaveFailed` is set only in `HandleError` (`chat-target-state.set-chat-target.cs:64-67`) and stays false across the early return, so `AiPage.SaveAsync` and `ProfilePage.SaveKeyAsync` clear the pasted key and reset the endpoint and model to the last snapshot (`AiPage.razor:487-490`, `ProfilePage.razor:168-171`). There is no "Chat target saved." toast. Reply sets `LastReplySucceeded = false` only inside `GetRequest`, which this return skips (`reply-as-filer.cs:53-56`). After one success it stays true, so `FeedbackItemPage.SendReplyAsync` clears the draft (`FeedbackItemPage.razor:36-38`) with no "Reply sent." toast. Revoke does not support the belief in the written impact. The confirm panel closes first (`CredentialList.razor:146-147`), the row stays, `FetchCredentials` is dropped on the same gate, and "Credential revoked." is only in `HandleSuccess` (`revoke-credential.cs:60-64`).

The remedy still fits. Submit, reply, rename, revoke, and both chat-target saves are `[EndpointAuthorize]`. `/api` challenges are 401, not a login redirect (`identity-session-cookie-challenge-server.cs:35-38`), and `HttpApiService` turns an empty 401 into "Unauthorized" (`http-api-service.cs:201-206`). `HandleError` then shows the bar and sets `SaveFailed`, so the key stays. `GetRequest` runs first and clears `LastReplySucceeded`, so the draft stays. Background loads can keep the skip. A failed read must not be reported as signed out. An agent catalog call still comes back `Completed: true` with a null slot; that result is RR-spa-app-06.

Corrected claim: Violation. On the WASM identity-session provider, an expired, rejected, or unreadable session drops a person's write and shows no error. Save chat target still clears the pasted key. A reply after a successful one still clears the draft.

Trigger (produced). The open tab is `InteractiveWebAssembly`, or `InteractiveAuto` after the WASM switch. The 24-hour sliding cookie has lapsed, `OnValidatePrincipal` has rejected the principal, or `GET api/identity/session` throws or returns a problem once.

Impact. The page still looks signed in. Feedback submit leaves the form. Save wipes the key and snaps the other fields back, with no toast and no error. A later reply clears its draft the same way. Revoke leaves the credential row in place and does not show "Credential revoked." Each gated action also spends one extra session GET. InteractiveServer with an authenticated circuit user is not this drop.

Fix. Do not gate person-started writes on that read, so the endpoint 401 reaches `HandleError` and the existing bar. Keep the skip for background loads, and return "could not read the session" separately from "signed out".

Recurrence. A handler test whose session read fails during Save and during a second Reply, expecting the error bar, the key still in the form, and the draft still in the box.

Status: complete
