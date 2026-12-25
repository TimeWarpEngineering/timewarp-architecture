# RR-spa-core-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-core-09 against the review standard, the finding's evidence, and the cited code.

RR-spa-core-09 Uphold

`AuthenticateAsync` (`passkey-ceremony-client.cs:135-192`) and `CompleteEntraChoiceExistingAsync` (`:194-251`) both send `StartPasskeyAuthentication.Command`, call `WebAuthnJsModule.GetCredentialAsync` with the same options and `preferHybrid`, and read `credentialId`, `clientDataJson`, `authenticatorData`, `signature`, and optional `userHandle`. Those five assignments match. `GetCredential` in `web-authn.ts:217-223` is the single JSON producer, and its comment names that shape for `CompletePasskeyAuthentication.Command`. Each method then completes in the browser with a different command: `CompletePasskeyAuthentication.Command` (`complete-passkey-authentication-contracts.cs:38-47`, route `api/identity/passkey/authenticate`) or `CompleteEntraBootstrapExisting.Command` (`complete-entra-bootstrap-existing-contracts.cs:21-29`, route `api/identity/entra/choice/existing`). Both commands carry the same five fields. Both methods call `NotifyIdentitySessionIfNeeded` on success and `ToProblem` otherwise.

Both paths run today: `sign-in-state.sign-in-with-passkey.cs:48` and `sign-in-state.use-existing-account-for-microsoft-365.cs:38`. The client's Design (`passkey-ceremony-client.cs:6-9`) says this type exists so the JSON-to-command mapping stays in one place. No Design sentence, analyzer, or test keeps the two method bodies apart.

Trigger is produced. Both ceremonies ship in the SPA. A change to the assertion JSON has to be edited in both readers. Impact holds as an Opportunity: the copies match now, so sign-in still works, and a later edit to one reader can leave the other on the old field names.

The account-merge handler `credentials-state.add-existing-passkey.cs:92-105` reads the same five fields after `GetCredentialAsync`. It starts `StartAddExistingPasskey`, completes on the existing session's API client, and does not issue a cookie, so it sits outside this sign-in pair. `RegisterAsync` and `credentials-state.add-passkey.cs` read an attestation payload (`attestationObject`, `transports`), a different browser answer.

The remedy fits. The two complete commands stay separate types because they are different endpoints. One private method that returns the five assertion fields, with each caller copying them onto its command, removes the duplicated JSON names. The shared start, failure returns, and `NotifyIdentitySessionIfNeeded` can live in that same method.

Status: complete
