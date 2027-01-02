## Session

- Implementation: Codex 489691 (2027-01-02)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-02T08:08:47Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 39202552-b387-4dd6-92e6-2f157169972f, max-turns 120, artifacts verdict.json — 2027-01-02T08:12:02Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T08:26:47Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T08:33:28Z
- Conflict: verify found origin/master (24109ee5e) conflicting in source/libraries/timewarp-mail-inbound/inbound-delivery.cs, source/libraries/timewarp-mail-inbound/inbound-inbox.cs, source/libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj; implement merges that commit and resolves (try 1 of 2) — 2027-01-02T08:26:53Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T08:41:44Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T09:13:32Z

## Goal (implementer restatement)

Add the first HTTP inbound adapter. It is Resend receiving: a Svix-signed `email.received` webhook, then a retrieve call for the body and the server-computed `authentication` object. The package is optional. `web-server` does not reference it.
The binding resolution is task 736, Decision 1. Locate `rfc/rfc.md` with `find kanban -type f -path '*/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md'` (exactly one match). Do not re-open it. SES, Postmark, Mailgun, Cloudflare, and Azure Communication Services stay unbuilt.
736-001 for the inbox row and the ack-after-commit rule.
- Add `TimeWarp.Mail.Inbound.Resend` as a packable project the template host does not reference. Typed `HttpClient` only. No Resend NuGet package, no AWS SDK, no Graph
- Verify `svix-id`, `svix-timestamp`, and `svix-signature` over the raw body. A bad signature is `401` or `400` and writes no row
- Commit a `RetrievePending` job for `(provider id, svix-id)` before `200`. The job is durable work, not a finished message. Restart retries an unfinished GET without another webhook. A repeat POST of the same id returns `200`, does not insert a second job, and does not depend on that POST to make progress
- Read SPF, DKIM, and DMARC from the retrieve `authentication` object only. Do not search MIME `Authentication-Results`. Map `null`, `unknown`, and `processing_failed` to `Unavailable` for both DKIM and DMARC. `InboundReplyTrust` attributes only when aligned DKIM is `pass` and DMARC is `pass`. DMARC `gray`, `fail`, and `missing` are not pass. SPF-only DMARC is not pass
- Parse the reply id from the address the provider accepted, not from header `To` and not from `received_for`
- Exclude the project directory in the existing `(true)` template modifier. Do not add a symbol
Resend receiving on a domain accepts every local part. Mail with no reply id is token `Absent` and the trust function rejects it on the webhook grade.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Blocked — open M3
- Round 3: Done
- Round 4: Done
## Notes

The conflict fix integrates provider-scoped replay with the shared inbox reply-token store and authorization callback.

The host registers InboundMailModule with PostgreSQL, ResendInboundModule and an IResendInboxHandler that authorizes named actions and consumes inbox effects using InboxWork.IdempotencyKey. Set ResendInbound:ApiKey, ResendInbound:WebhookSecret and a stable ResendInbound:ProviderId (default `resend`). Forward the unmodified POST bytes and three Svix headers to ResendInboundWebhook.Handle and return its status. The handler refuses volatile storage with 503. The worker runs at startup and every 30 seconds.

The adapter accepts one unambiguous top-level `to` address in the [retrieve response](https://resend.com/docs/api-reference/emails/retrieve-received-email). Multiple addresses or an unrecognized local part supply no binding. The adapter passes the accepted reply local part to InboundInbox.Correlate along with the parsed sender. The shared inbox resolves mailbox confirmations stored through PrincipalEmailVerification. The inbox resolves the principal, recipient hash and purpose from the token issued by IssueReply. An unknown reply id is Invalid. Trust remains in InboundReplyTrust. Test HTTP responses are local fixtures.

## Results

Added the optional TimeWarp.Mail.Inbound.Resend package. It verifies signed delivery bytes, commits a deduplicated retrieval job before acknowledging, and retries pending GETs on startup and subsequent passes. The typed client uses the receiving server's authentication verdicts and the accepted address for reply binding. The generated host stays independent of the adapter.

Round 1 fixes address M1 by adding the inbound Resend package to the expected release set and removing the duplicated count. For M2, the earlier log showed the passing classes but omitted the invocation. The fresh run below supplies the exact command and results.

The merge with master at 81b04cfe0 retains SPF evidence and provider filtering alongside shared token correlation and authorization at consumption. Both test assemblies retain access to inbox internals.

Round 2 M3 is fixed. The module setup instructions now direct hosts to issue replies through InboundInbox and describe the handler's roles in sender verification, authorization and idempotent effects. Runtime behavior is unchanged.

CI run 53273908863 exposed two replay failures after #958 landed. The adapter now leaves sender verification to the shared inbox. The replay tests confirm the mailbox before expecting text or a named action, and require browser confirmation for an unverified sender.

### How to validate

- Smoke by submitting a signed email.received event twice, restarting before retrieval, and serving a failed GET followed by a successful GET. Repeat with one byte changed under the original signature.
- Expect two 200 responses and one pending job, then a single effect after retry without another POST. Expect 401 and no new row for changed bytes. A catch-all recipient and SPF alone cannot authorize a reply.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/libraries/mail-inbound/resend-inbound-tests.cs tests/container-apps/web/web-infrastructure-tests/postgres-inbox-tests.cs tests/libraries/mail-adapters/mail-adapter-tests.cs tests/libraries/mail-inbound/inbox-recovery-tests.cs tests/libraries/mail-inbound/inbound-reply-trust-tests.cs tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs`
  - `resend-inbound-tests.cs` passed raw-body verification, volatile-store refusal, verdict and address mapping, isolated retry and single consumption.
  - `mail-adapter-tests.cs` passed outbound regression coverage for the shared Svix verifier.
  - `inbox-recovery-tests.cs` passed replay and cursor recovery.
  - `inbound-reply-trust-tests.cs` passed the trust and reconciliation checks.
- The first conformance run reported PK010 because the PostgreSQL test lived in the inbox library namespace. Moved it to a test namespace and kept imports inside the templateRepository group. The three project test files below have no standalone guard. The dev CLI supports both by class. The architecture model is a helper compiled by its suite.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/postgres-inbox-tests.cs tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs tests/tools/dev-cli-tests/release-packages-tests.cs` passed all six classes in the fix pass.
  - `postgres-inbox-tests.cs` passed live PostgreSQL commit, duplicate POST, rejection and restart checks.
  - `architecture-conformance-tests.cs` passed model and solution checks including `architecture-package-model.cs`.
  - `release-packages-tests.cs` passed the exact package set and version check, master publishing checks and workflow checks.
- `ganda repo audit --fix` passed in the fix pass with 48 passed, 0 failed and 6 warnings. The report lists build settings, gitignore scope, an active task on another branch, TimeWarp.Mail version lookup, workflow settings and written paths.

#### Conflict resolution validation

- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/libraries/mail-inbound/resend-inbound-tests.cs tests/libraries/mail-inbound/reply-token-tests.cs tests/libraries/mail-inbound/inbox-recovery-tests.cs tests/libraries/mail-inbound/inbound-reply-trust-tests.cs tests/container-apps/web/web-infrastructure-tests/postgres-inbox-tests.cs` passed all five selections.
  - `resend-inbound-tests.cs` passed including named-action authorization with an issued reply address and provider-specific retry.
  - `reply-token-tests.cs` passed binding, expiry and single-use checks.
  - `inbox-recovery-tests.cs` passed shared replay and recovery checks.
  - `inbound-reply-trust-tests.cs` passed verdict and reconciliation checks.
  - `postgres-inbox-tests.cs` passed in the project lane with durable webhook and restart coverage.
- `ganda repo audit --fix` passed with 48 checks passed, 0 failed and 6 warnings covering build settings, gitignore scope, other live tasks, TimeWarp.Mail release lookup, workflow settings and written paths.

#### Round 2 M3 validation

- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/tools/dev-cli-tests/release-packages-tests.cs` passed all three classes in the project runner. This file has no standalone guard.
- `ganda repo audit --fix` passed with 48 checks passed, 0 failed and 6 warnings. No files changed during the audit.

#### CI fix pass 4

- Applied the landed mailbox verification dependency from #958 (`c537d45ea`) to exercise the same inbox behavior as CI run 53273908863.
- `./bin/dev build` passed with 0 errors and 0 warnings after qualifying System.TimeProvider in the fixture.
- `./bin/dev test tests/libraries/mail-inbound/resend-inbound-tests.cs tests/libraries/mail-inbound/inbound-reply-trust-tests.cs tests/libraries/mail-inbound/reply-token-tests.cs` passed all three runfiles.
  - `resend-inbound-tests.cs` passed both previously failing replay assertions and the unconfirmed sender case.
  - `inbound-reply-trust-tests.cs` passed.
  - `reply-token-tests.cs` passed.
- `inbox-replay-case.cs` and `architecture-package-model.cs` lack standalone JARIBU_MULTI entry points. CI runs their containing suites.

- `ganda repo audit --fix` passed with 49 passed, 0 failed and 5 warnings covering build settings, gitignore scope, TimeWarp.Mail release lookup, workflow settings and written paths.

### Review disposition

- Outcome: clean after 4 rounds, with the general axis in each round. Round 4 covered CI fix pass 4 and raised no new findings.
- Final counts: 1 bug fixed (M1), 2 nits fixed (M2, M3), 0 open, 0 wontfix.
- Records: `review/review-framework.md` and `review/round-4/merged.md`.
