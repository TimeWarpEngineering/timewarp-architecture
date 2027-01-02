## Session

- Implementation: Codex, task 736-002 (2027-01-02)
- Fix pass 2 (2027-01-02) addresses M1 through M5 under the existing goal and checklist.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-02T07:45:06Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 387dc67f-9c98-4f59-ac7a-195ec911fec6, max-turns 120, artifacts verdict.json — 2027-01-02T07:49:14Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T08:02:53Z

## Goal (implementer restatement)

Mint the reply address task 736 resolved and correlate an inbound delivery back to the stored row. The local-part is an unguessable id. It is not an HMAC payload.
736-001 for the inbox row this id points at. When `EmailMessage` gains `ReplyTo` (task 726-001), outbound mail writes this local-part. Until that property exists, the issuer is callable without it.
- Mint a 128-bit id from a CSPRNG. Encode it in base32 with no dots. The local-part is `reply+` plus that id, at most 64 octets, or the mint fails
- Compare the id case-insensitively. Store purpose, correlation id, the outbound recipient's `PrincipalId`, `InboundReplyTrust.RecipientHash` of the outbound addr-spec (64 lowercase hex characters), expiry, consumption, and the outbound `Message-Id` on the row. Do not put those fields in the address. `Decide` treats a matching address with a different principal as unbound, and it treats a different verified address of the same principal as unbound when that stored hash does not equal `RecipientHash` of the aligned `From`. Pass that stored hash into `Decide` on every authentic token, not only when the local-part was rewritten. Do not pass the addr-spec where the hash belongs
- An unknown id is `Invalid`. Scanned mail with no id is `Absent`, not a failure
- `NamedAction` consumption is unique in the same commit as the effect. A second delivery is not a second action
- Every authentic token path checks the stored recipient hash against `RecipientHash` of the aligned `From`, including when the local-part still contains the id. A verified address of the same principal does not bind the token when its hash differs. The raw addr-spec is not a match. `In-Reply-To` and `References` select the row only together with the id, or, when the local-part was rewritten, only when that same recipient hash matches and the stored `PrincipalId` equals the verified principal. They never authorize alone
- Do not stamp `HttpContext.User`. Do not take `IProtectedSecretStore`. The executor calls the command's existing policy as an explicit principal argument
`ThreadText` ids are reusable until expiry. Each inbound `Message-Id` is still single-use in the inbox from 736-001. The purpose field is the action binding Decision 4 calls the action id stored with the token. Arguments are not stored on the row and are not put in the address.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Done
## Notes

- Decision 2 uses the inbox primary key for a single token row. The memory lock and PostgreSQL transaction advisory lock serialize the consumption check and the writes to that row and its inbox effect.
- The adapter supplies the delivered local-part and explicit rewrite evidence. A direct id takes precedence. A rewrite checks In-Reply-To first, then References from newest to oldest. Header To supplies neither input.
- M1 adds the RFC 736 Decision 2 dependency from MailInbound to Mail to the architecture model.
- M2 checks the principal and recipient before expiry or consumption on rewritten replies. An unbound parent leaves the message tokenless.
- M3 preserves a caller-supplied Message-Id. For transport-assigned IDs, call RecordReplySend with the issued message and send result. An accepted send without an ID supports direct replies only.
- M4 gives consumers InboxWork.IdempotencyKey. A named action keeps one random key across competing replies and late parent recording. Other work uses the effect and disposition.
- M5 requires the host command policy on Replay and Consume. Null throws before processing and an explicit denial rejects the action.
- The template excludes the optional inbound library and its tests. No generated app or UI changes.

## Results

Outbound mail can carry a short, random Reply-To address. The inbox resolves the stored purpose, correlation, principal and recipient hash before deciding what a reply may do. Rewritten recipients require a verified match before threading headers can recover the binding. Named actions require the host command policy and consume the token with the inbox effect. Thread replies can reuse the address until expiry. Transports such as Resend can assign the outbound Message-Id after issuance. Consumers use InboxWork.IdempotencyKey to deduplicate external writes across retries.

### Review disposition

- Disposition: clean. Two rounds, effort 2, roster `general`.
- Final counts: 3 bugs fixed (M1, M2, M3), 2 suggestions fixed (M4, M5), 0 open, 0 wontfix.
- Round 2 reviewed the fix delta at 549f693b1 by reading the code and the recorded results. It ran no gates.
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

### How to validate

- Smoke — run the build and selected tests below with Docker available for PostgreSQL.
- Expect — the recipient and principal must both match. Forged token facts and unknown ids cannot run an action. Two distinct inbound messages spend one named action at most once, even across restart. Thread text accepts distinct messages until expiry.
- `./bin/dev build` passed with 0 warnings and 0 errors after replacing the bare GUID identifier flagged by TWA0056 with an opaque string action key.
- `./bin/dev test tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs tests/libraries/mail-inbound/reply-token-tests.cs tests/libraries/mail-inbound/inbound-reply-trust-tests.cs tests/libraries/mail-inbound/inbox-recovery-tests.cs tests/container-apps/web/web-infrastructure-tests/postgres-inbox-tests.cs --max-parallel 1` passed all six selections.
  - `architecture-conformance-tests.cs` passed model and solution checks through its project, including Check_Should_FindNoRefusedEdge.
  - `architecture-package-model.cs` supplies the model for that project and has no standalone guard.
  - `reply-token-tests.cs` passed unbound spent and expired parent cases, late Message-Id recording, stable retry keys, required policy, competing replies and thread expiry.
  - `inbound-reply-trust-tests.cs` passed trust decisions and in-memory replay.
  - `inbox-recovery-tests.cs` passed failure isolation, mailbox reset and attachment recovery.
  - `postgres-inbox-tests.cs` passed the live PostgreSQL restart selection through its project without a standalone guard.
  - `inbox-replay-case.cs` is shared support without a standalone guard. Both memory and PostgreSQL suites exercised it.
- `ganda repo audit --fix` passed 48 checks with 0 failures and 6 warnings, including an unresolved latest TimeWarp.Mail release.
