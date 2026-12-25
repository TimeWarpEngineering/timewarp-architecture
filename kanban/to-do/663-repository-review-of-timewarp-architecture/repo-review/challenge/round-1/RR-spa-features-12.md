# RR-spa-features-12 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-features-12 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding says a passkey expiry is classified by searching error text for “expired.” I’ll trace both sign-in paths and the server problem text.

RR-spa-features-12 Refute

Leaving the passkey prompt open ends in the browser and leaves the Microsoft 365 choice on the page. The client never receives the passkey challenge problem, so it does not show "Session expired" or replace the choice with "Sign in with Microsoft 365 again."

`WebAuthnAuthentication.BuildOptionsJson` sets `Timeout = 60_000` (`source/libraries/timewarp-identity/ceremonies/webauthn/webauthn-authentication.cs:51`). `web-authn.js` passes that value to `navigator.credentials.get`. Firefox keeps a requested timeout in the 15–120 second range, so 60 seconds stands. Chrome raises a 60-second request to its 3-minute minimum. Both end the prompt before the authentication challenge store’s 5-minute TTL (`in-memory-challenge-store-core.cs:45`, registered with the default in `in-memory-identity-stores-module-infrastructure.cs:48`). The parked Microsoft 365 record lasts 10 minutes (`in-memory-parked-entra-claims-store-infrastructure.cs:16`, `entra-choice-cookie-application.cs:17`), and it is still there when the prompt closes.

A browser timeout or dismissal returns `{ ok: false, name: "NotAllowedError" }` (`web-authn.js:127-128`, `137-177`). `WebAuthnJsModule` turns that into `PasskeyCeremonyFailure` (`web-authn-js-module.cs:97-99`). `UseExistingAccountForMicrosoft365` handles that result on its own (`sign-in-state.use-existing-account-for-microsoft-365.cs:46-57`): it sets `CeremonyFailed` and publishes the passkey warning ("No passkey on this device"). It does not call `FailMicrosoft365ChoiceAsync`, so `Microsoft365ChoiceValid` stays true and `ChooseMicrosoft365Page.razor:48-54` keeps both choice buttons. A second click runs `StartPasskeyAuthentication` again and can still attach the parked sign-in.

`CompleteEntraBootstrapExisting` returns `ChallengeInvalid("authentication")` only after a credential has been posted and the challenge consume fails (`complete-entra-bootstrap-existing-handler-application.cs:82-86`). That detail always contains the word "expired" (`identity-problems-application.cs:43-47`), and `IsExpired` would treat it as an expired Microsoft 365 choice (`sign-in-state.create-account-from-microsoft-365.cs:76-86`). The stated wait never posts that credential. The same handler returns the distinct `EntraChoiceExpired` problem when the park itself is gone (`complete-entra-bootstrap-existing-handler-application.cs:59-63`, `identity-problems-application.cs:266-271`). The create-account handler has no passkey step and returns only that problem (`complete-entra-bootstrap-create-handler-application.cs:37-41`).

ORACLE_RESULT: Done

Status: complete
