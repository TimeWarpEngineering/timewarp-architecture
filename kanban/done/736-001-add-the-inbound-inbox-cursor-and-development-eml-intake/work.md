## Session
- Fix pass 2, 2027-01-02. Address round 1 M1 through M7 against the goal and checklist below.
Implementation 2027-01-02, Codex
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-01T22:00:24Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 69742a96-0aae-46e2-9beb-bef951470023, max-turns 200, artifacts verdict.json — 2027-01-01T22:04:59Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-01T22:40:17Z

## Goal (implementer restatement)
Build the inbound inbox, the mailbox cursor, the plain-text reduction, and the development `.eml` intake. No vendor SDK. `web-server` does not reference this library. No new `.template.config/template.json` symbol and no `Use*` switch.
- Add `source/libraries/timewarp-mail-inbound/` (`PackageId` `TimeWarp.Mail.Inbound`, namespace `TimeWarp.Mail.Inbound`). Exclude that directory in the existing `(true)` modifier in `.template.config/template.json`. Do not add a symbol
- Move `InboundReplyTrust` and `VerifiedPrincipalEmail` into this library so it does not reference `web-application`. If task 726-001 has already moved `platform/mail`, take the types from their new home. The verification ceremony from 736-003 compiles into this same assembly. `Issue` stays internal. Do not make it public, and do not declare `InternalsVisibleTo` for the web application or for a host feature. The library does not reference EF, Graph, MailKit, or a vendor SDK
- `web-server` does not reference the library. A host adds a `ProjectReference` or `PackageReference` and an `IModule` registration
- A compilation check has two results. The production caller, compiled inside `TimeWarp.Mail.Inbound`, calls `VerifiedPrincipalEmail.VerificationBoundary.Issue` and succeeds. An ordinary host feature compiled in the web application assembly, the way `Profile` is, calls `Issue` and fails. Do not make `Issue` public, and do not friend the web application, to turn the second compilation green
- Record an envelope only after the transport check. A bad signature is not a row. Commit the retrieval job before acknowledging a webhook. Fetch the message after that commit, and retry a `RetrievePending` job on restart without another webhook
- Store delivery evidence separately from the effect. Webhook evidence is `(provider id, event id)` and the event id is never empty. Mailbox evidence is `(mailbox id, uid validity, uid)`. The effect is one row per normalized RFC 5322 `Message-Id`. A missing `Message-Id` uses the provider event id or `(mailbox id, uid validity, uid)` and does not join another message. An unauthenticated delivery is not evidence and cannot claim that effect key. Differing bodies under one `Message-Id` do not create a second effect
- `InboundReplyTrust.Reconcile` is the effect disposition. It is order-independent. A tokenless webhook must not suppress a verified mailbox `UntrustedText`. A mailbox copy must not suppress a webhook `NamedAction`. Evidence that arrives before `Consumed` can raise the disposition and must not create a second effect. `Finalizes` is true only for `NamedAction` and `UntrustedText`. `Reconcile(executed, evidence)` sets `Run` only when the new rank is strictly higher. A consumed `BrowserConfirmation` still admits `NamedAction`. A consumed `Rejected` still admits `UntrustedText`. The higher effect runs once and the consumed effect does not run again
- Row states are `RetrievePending`, `Stored`, `Decided`, `Consumed`. Replay is by that state and by the disposition already consumed. `RetrievePending` retries the fetch and does not wait for another webhook. `Stored` decides and does not move the cursor. `Decided` runs the consumer when that disposition is not consumed. `Consumed` records the disposition that ran. A consumed `NamedAction` does not run again. A consumed `UntrustedText` does not create a second proposal and still admits `NamedAction`. A consumed `BrowserConfirmation` or `Rejected` stays open for a strictly higher disposition. A bounded retry that stores `Rejected` after `VerdictPending` is that explicit transition, not a rank increase
- The cursor stores uid validity. A mismatch resets `last seen uid`. Advance from `Decided` or from `Consumed` when every kept attachment is durable or explicitly dropped. `VerdictPending` and `RetrievePending` and `Stored` do not advance. A crash after `Consumed` and before the cursor write still advances under that attachment rule, and does not write the bytes a second time. After a bounded retry, store `Rejected` and advance
- Memory inbox when postgres is off. The cursor dies with the process. Durable rows sit behind the existing `#if postgres` gate. Do not use `IFeedbackAttachmentBlobStore`
- The development `.eml` or local HTTP intake is registered only for the Development host. A missing verdict stays `Missing`. The intake does not parse `Authentication-Results` and does not invent a `Pass`. A scan that cannot prove DKIM and DMARC stays `Missing`, and `Decide` then returns `VerdictPending`
- Plain-text reduction prefers the text part, does not fetch remote images, and does not decode a `data:` URI. Failure yields empty untrusted text. `UntrustedText` does not write a stage or call a mutating tool
CrunchIt keeps tag parsing. This library does not map `[PRE CLOSE]`, `[P&L READY]`, `[Sales Tax Complete]`, or `[FINAL MONTH END REPORTS]` to a stage. A proposal a human confirms is the caller's job.
Task 731 is the durable blob port. Until it exists, a kept attachment blocks the cursor. Task 728 is the drainer. This task does not add Hangfire, TickerQ, or Wolverine.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7

- Fix pass 2 addressed M1–M7. Package and inventory checks now include inbound mail. Replay collects failures while continuing other deliveries and cursor writes. A mailbox reset retires unfetched UIDs and rejects unresolved old verdicts because the old UID can no longer be fetched. Retrieved effects finish before retirement. Interrupted imports propagate I/O errors and retries preserve attachment outcomes.
- The integration group runs the same restart scenario as memory using PostgresTestAvailability and a fresh database. Only the template repository builds the inbound fixture in web-infrastructure-tests.
- Round 2: Done
## Notes

- The opt-in module uses the existing PostgresDbOptions connection or the Aspire postgres-db connection. Without a configured database the inbox and cursor live in memory. The first PostgreSQL commit initializes the inbox table and indexes. The role needs schema creation rights.
- The adapter verifies transport before calling Accept and acknowledges only after a successful return. The host calls Replay at startup and on subsequent passes. Task 728 owns scheduling. External consumers must deduplicate by effect key and disposition across a crash between their own commit and the inbox commit.
- Queue mailbox UIDs in scan order after StartScan. PendingAttachments returns unresolved references for task 731. Only an explicit drop or a durable receipt clears a reference. Three unsuccessful verdict retries store Rejected.
- The development host calls AddDevelopmentIntake with its host environment. Local MIME reduction uses MimeKit.Core and takes only the text body. No vendor client or live transport is registered.
- The compilation fixture builds the issuer source with a ceremony call and compiles the same call as web-application against the compiled library. The real ceremony belongs to 736-003. Decision and ReconciledEffect are namespace-level records to meet CA1034. VerificationBoundary and Issue are internal.

## Results

Add the optional TimeWarp.Mail.Inbound library for authenticated retrieval jobs, message-level reconciliation and mailbox cursor recovery. PostgreSQL persists delivery evidence, consumed dispositions and attachment decisions across restarts. Hosts without PostgreSQL use memory. Development hosts can import local .eml files without trusting sender verdicts. Replay reports delivery failures after processing independent work. A mailbox reset retires obsolete UIDs, and retries keep previous attachment receipts. The stock web server has no inbound dependency.

### Review disposition

- Outcome: `accepted-exceptions` after 2 rounds with the `general` reviewer (effort 3, then effort 2). Files are in `review/review-framework.md`, `review/round-1/` and `review/round-2/`.
- Final counts: bug 6 fixed, suggestion 1 fixed, nit 2 wontfix, 0 open.
- M1 through M7 are fixed in 0a1b9e53b.
- M8 (nit, wontfix): the comment at `source/Directory.Build.props:13` still says 15 packages. It is a stale count in a comment, and the release package test enforces the real set of 16. Decided by the reviewer.
- M9 (nit, wontfix, constructed trigger): a mailbox whose UIDVALIDITY returns to an earlier value skips a UID that was retired before it was fetched. RFC 3501 requires the value to increase, and no org mailbox is known to do this. Decided by the reviewer.

### How to validate

- Smoke — run the following gates with Docker available or PostgresDbOptions__ConnectionString configured for a test server that permits database creation.
- Expect — independent effects complete despite retrieval and consumer errors. A reset stops obsolete fetches. Failed reads leave no evidence. Unresolved attachments block the cursor. Both stores recover and upgrade each effect only once.
- `./bin/dev build` passed with 0 warnings and 0 errors after fixing exception handling, test file length and database setup diagnostics.
- `./bin/dev test tests/libraries/mail-inbound/inbound-reply-trust-tests.cs tests/libraries/mail-inbound/inbox-recovery-tests.cs tests/container-apps/web/web-infrastructure-tests/postgres-inbox-tests.cs tests/tools/dev-cli-tests/release-packages-tests.cs tests/tools/dev-cli-tests/analyzer-exception-inventory-tests.cs` passed all seven selections.
  - `inbound-reply-trust-tests.cs` passed 21 tests including oversized IDs and memory replay.
  - `inbox-recovery-tests.cs` passed 3 tests for failure isolation, UID resets and interrupted imports with attachment retries.
  - `postgres-inbox-tests.cs` passed 1 live restart test in the integration group.
  - `release-packages-tests.cs` passed 17 tests including the 16-package inventory.
  - `analyzer-exception-inventory-tests.cs` passed 23 tests including the generated app exclusions.
- The last three files run as project selections without standalone JARIBU_MULTI guards. `inbox-replay-case.cs` and `architecture-package-model.cs` are support files exercised through their suites.
- `issuance-boundary-tests.cs` passed 1 test in the initial implementation. The fix pass did not change that file.
- `./bin/dev test --project dev-cli-tests` passed.
- `./bin/dev test --project architecture-conformance-tests` passed all 4 tests after binding the inbound project to its assembly name and adding the integration test dependency.
- `./bin/dev template-smoke` passed SmokeDefault (734 web, 14 API and 19 common tests) and built SmokeNoPostgres. The generated web infrastructure tests have no inbound dependency.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 5 warnings covering build settings, gitignore scope, unresolved TimeWarp.Mail release, workflow settings and written paths.
