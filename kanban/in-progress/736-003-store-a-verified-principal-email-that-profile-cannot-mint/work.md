## Session

- Implementation: Codex, 2027-01-02, task 736-003
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-02T07:43:34Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e6a84a5c-2b80-44df-b28e-84e27f43d350, max-turns 120, artifacts verdict.json — 2027-01-02T07:51:48Z
- Fix pass 2, 2027-01-02. Address round 1 findings M1 and M2 on the verification sender dependency and store documentation.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T08:02:36Z

- Fix pass 3, 2027-01-02. Integrate origin/master 291c88cf1 into the task branch and preserve verified sender lookup and reply-token correlation.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T08:24:13Z
- Conflict: ci found origin/master (291c88cf1) conflicting in source/libraries/timewarp-mail-inbound/inbound-inbox.cs, tests/libraries/mail-inbound/inbox-replay-case.cs; implement merges that commit and resolves (try 1 of 2) — 2027-01-02T08:18:45Z

## Goal (implementer restatement)

Store a verified principal email that profile cannot mint
Add the only production caller of `VerifiedPrincipalEmail.VerificationBoundary.Issue`. A profile address the user typed is not that caller. Until this store exists, `InboundReplyTrust` full-pass dispositions stay unreachable in production. `Issue` is internal and the credential constructor is private. This store compiles into `TimeWarp.Mail.Inbound`, the same assembly as `VerifiedPrincipalEmail` (736-001). It does not compile into the web application assembly. Do not make `Issue` public. Do not grant the web application `InternalsVisibleTo`. The compilation check on 736-001 proves this caller can issue a credential and an ordinary host feature cannot.
The binding resolution is task 736, Decision 3. Locate `rfc/rfc.md` with `find kanban -type f -path '*/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md'` (exactly one match). Do not re-open it.
- Persist a verification ceremony (principal id, address, timestamp, ceremony id). Call `VerifiedPrincipalEmail.VerificationBoundary.Issue` only after that ceremony succeeds. Do not add a public constructor that takes an address and a timestamp. The credential carries the same `PrincipalId` as the ceremony
- `Profile.SetEmail` does not call `Issue` and gains no verified-at field. Directory sync that calls `SetEmail` is not verification
- The ceremony is an in-app confirmation of the address. A matching `From:` header is not the ceremony
- Inbound trust reads this store. It does not compare `Profile.Email`
- `SmokeNoPostgres` keeps an in-memory ceremony list that dies with the process. Durable rows sit behind the existing `#if postgres` gate
`BrowserConfirmation` from `InboundReplyTrust` is an in-app step for the principal on the reply-token row. It is not mail sent to the header `From`, and it does not by itself mark the address verified.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
- Round 3: Done
## Notes

The host passes its signed-in principal to both operations and configures IEmailSender. RequestAsync sends a random code to the requested mailbox. Confirm checks that code within 15 minutes and consumes it atomically. A tokenless shared mailbox with more than one verified principal fails closed. The optional inbound library is excluded from generated app source. Its module selects process-local memory without a PostgreSQL connection and reuses the gated PostgreSQL inbox rows otherwise.

## Results

Inbound mail now resolves sender credentials from confirmed address records in the inbox transaction. A one-time code entered in the app binds the address to the principal and records the confirmation time and ceremony ID. Profile edits, directory sync, and browser confirmation leave these records untouched.

Reply correlation now resolves the stored credential before checking rewritten replies. A token selects its own verified principal even when several principals have confirmed the same mailbox.

The package model allows MailInbound to use Mail for verification codes (M1). The module and PostgreSQL store now document the sender requirement and the verification rows (M2).

Review disposition: accepted-exceptions after three rounds with one general reviewer (effort 2, then 1, then 1). One bug (M1) and two nits (M2, M3) were raised. M1 and M2 are fixed, M3 is wontfix, and none are open. M3: the merge left two `MailInbound -> Mail` entries in `architecture-package-model.cs`, one from 736-002 and one from this task. Both reasons are true and the model still validates, so the reviewer did not hold the walk for it. Delete one entry the next time that list is edited. The record is in `review/review-framework.md`, `review/round-1/`, `review/round-2/` and `review/round-3/`.

### How to validate

- Smoke by requesting an address confirmation, submitting a wrong code, then submitting the mailed code twice for the same signed-in principal. Replay an aligned mailbox delivery and a matching authenticated reply.
- Expect only the first correct submission to succeed. Before confirmation, a matching sender cannot authorize an action. After confirmation the mailbox can produce UntrustedText and a fully bound reply can produce NamedAction.
- `./bin/dev build` passed with zero warnings and zero errors after correcting type-stem names and qualifying System.TimeProvider. The round 1 fix build also passed with zero warnings and zero errors.
- `./bin/dev test tests/libraries/mail-inbound/{inbound-reply-trust-tests,issuance-boundary-tests,inbox-recovery-tests}.cs` passed in one invocation.
  - `inbound-reply-trust-tests.cs` passed, including challenge replacement, expiry, ambiguous attribution, and memory isolation.
  - `issuance-boundary-tests.cs` passed, including the web application compilation refusal.
  - `inbox-recovery-tests.cs` passed.
  - `inbox-replay-case.cs` has no standalone JARIBU_MULTI guard. The trust runfile exercised it in memory. CI runs its PostgreSQL restart path through PostgresInbox_Given_.
- `ganda repo audit --fix` passed on the initial tree (49 passed, zero failed, five warnings) and the round 1 fix (48 passed, zero failed, six warnings). The fix report lists build settings, gitignore scope, TimeWarp.Mail version discovery, workflow settings and unmatched paths, plus an informational entry for the active 736-002 walk.
- `./bin/dev test --project architecture-conformance-tests --filter-class Solution_Given_` passed after the M1 fix. PK010 accepts the MailInbound to Mail reference.
  - `architecture-package-model.cs` has no standalone JARIBU_MULTI guard. The project check exercises it through `architecture-conformance-tests.cs` and CI runs the full project.

#### Fix pass 3

- Smoke by replaying direct and rewritten replies after confirming the mailbox for another principal, then for the token owner.
- Expect only the confirmed token owner to authorize a named action. A spent token cannot repeat it after restart.
- `./bin/dev build` passed with zero warnings and zero errors.
- `./bin/dev test tests/libraries/mail-inbound/{inbound-reply-trust-tests,inbox-recovery-tests,reply-token-tests}.cs` passed in one invocation.
  - `inbound-reply-trust-tests.cs` passed the shared restart and upgrade sequence in memory.
  - `inbox-recovery-tests.cs` passed.
  - `reply-token-tests.cs` passed both lookup paths, sender binding, expiry and single use.
  - `inbox-replay-case.cs` is a shared helper without a standalone JARIBU_MULTI guard.
  - `postgres-inbox-tests.cs` has no standalone JARIBU_MULTI guard. CI runs the PostgreSQL restart case.
- `ganda repo audit --fix` passed with 48 checks passed, zero failed and six warnings.
