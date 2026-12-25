# RR-identity-08 by grok-4.7 (reviewer-grok)

I'll judge only RR-identity-08 against the review standard, the finding, and the cited code. Reading those sources first.

The claim is that three passkey handlers copy the same assertion steps while a Design region still says there is one consumer. I'll read those handlers and the registration ceremony they cite.

RR-identity-08 Revise

Corrected claim: Opportunity. Two handlers share one Authentication assertion ladder, and the merge handler shares it only through verification. The authentication handler's Design still says that ladder has one consumer.

`CompletePasskeyAuthentication` (lines 95–142) and `CompleteEntraBootstrapExisting` (lines 66–111) both select the relying party, decode the four assertion fields, consume an Authentication challenge, refuse a missing or revoked passkey with `AuthenticationFailed`, load the principal, verify, log the failure reason, and return `Quarantined` when that principal is inactive. `CompleteAddExistingPasskey` (lines 80–114) repeats the prefix with a Merge challenge and calls `WebAuthnAuthentication.Verify` immediately after the revoked-credential check. Its account decision comes later: `AlreadyOnThisAccount` at lines 116–119, the principal load at lines 121–125, then `AccountNotMergeable` at lines 127–130. `Principal.IsActive` is already false when `MergedIntoPrincipalId` is set (`principal.cs:54`). The two refusals are different 403 bodies (`identity-problems-application.cs:92–96` and `:259–263`).

The stale sentence is `complete-passkey-authentication-handler-application.cs:14–15`: task 131-002, "not shared with a second handler." `CompleteEntraBootstrapExisting` lines 5–6 already say it follows that Authentication order. `PasskeyRegistrationCeremony` was extracted in that same task where two ladders matched byte for byte (`passkey-registration-ceremony-application.cs:7–10`). Its failure response includes the WebAuthn reason (`:91–93`, `identity-problems-application.cs:64–68`). The assertion handlers keep that reason in the log and return generic `AuthenticationFailed` (`:85–89`). Those are the only three product calls to `WebAuthnAuthentication.Verify`.

Impact. Consume-before-verify, and one generic failure for an unknown or revoked credential, are hand-copied in three handlers. A shared method that returns the principal, or that treats an inactive account as its own problem, changes the merge handler: the caller receives "Account quarantined" for an inactive source, and a missing principal becomes `AuthenticationFailed` before `AlreadyOnThisAccount`. RR-identity-09 is the audience and tenant policy after this ladder. Those steps stay in the handlers on either shape.

Fix. Add one assertion method that takes the ceremony type, decodes, consumes, finds the credential, verifies, logs, and returns the verified credential or a generic problem. Callers keep relying-party selection, as registration does. The two Authentication handlers then load the principal and return `Quarantined`. The merge handler keeps `AlreadyOnThisAccount`, the principal load, and `AccountNotMergeable`. Replace the single-consumer Design sentence. Keep the WebAuthn failure reason out of the response body. Recurrence: one product path calls `WebAuthnAuthentication.Verify`, and a merge of an inactive source still expects `AccountNotMergeable`.

Status: complete
