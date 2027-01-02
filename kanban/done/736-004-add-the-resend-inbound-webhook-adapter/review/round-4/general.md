# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 81b04cfe0164dd892d116a7512559fa3c439677f..009f47d47d2cdc8e0a8f8da9da371372e186377b
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/tools/dev-cli-tests/release-packages-tests.cs:72

Violation in round 1: the packable TimeWarp.Mail.Inbound.Resend project was missing from the exact release-package list. Fixed in 239ae5ee9 by adding the id to the expected list and removing the duplicated count. The assertion is still an exact set match. This round's change does not touch the test and adds no packable project.

### M2 — Severity: nit — Status: fixed

- Location: kanban/in-progress/736-004-add-the-resend-inbound-webhook-adapter/work.md

Round 1: one validation command was recorded as the literal text `undefined`. Fixed: work.md gives the exact ./bin/dev test command and a result for each selected file. The new CI fix pass 4 section also records its exact command and results.

### M3 — Severity: nit — Status: fixed

- Location: source/libraries/timewarp-mail-inbound-resend/resend-inbound-module.cs:6

Opportunity in round 2: the module's Design region told hosts that IResendInboxHandler supplies their stored reply bindings, although InboundInbox owns them. Fixed in 78060ef5c. This round updates the region again to match the new code: sender addresses are confirmed through PrincipalEmailVerification, and the handler only authorizes named actions and applies effects idempotently. That matches the two members left on the interface.

## Reviewer notes

Reviewed the change since 34a686303: defc86994, which applies the landed #958 patch, and 254839c39, which adapts the Resend adapter and its tests. Also read the full receiver and module, the inbox correlation code, PrincipalEmailVerification, the PostgreSQL inbox test, the failed CI log and the updated work.md record.

Cause: the CI log shows the two failures the implementer names, Replay_Should_RetryFailedGetWithoutRedelivery and Replay_Should_AuthorizeNamedActionWithStoredBinding. Correlate now sets VerifiedPrincipalEmail from stored ceremonies, so a credential supplied by the handler is discarded. The diagnosis is right.

Adapter: ResolveAsync is gone from IResendInboxHandler and nothing still calls it. The receiver passes the parsed From address and the server verdicts, and the inbox decides who the sender is. This is a sound deletion: a host can no longer assert a verified sender. The verdict mapping, accepted-recipient parsing and provider-scoped replay are unchanged.

Tests: the fixture requests and confirms a code through the real ceremony instead of issuing a credential directly. The existing assertions are intact, and the new unverified-sender test covers the negative case.

Dependency patch: its added and removed lines under source and tests are identical to the first-parent change of c537d45ea. A read-only merge-tree against the locally known origin/master was conflict free, and the merged result differs from master only by this task's files.

Record: work.md covers the files this task changed in the pass. The PostgreSQL inbox and architecture suites were not rerun after the patch and are left to CI. The Design regions match the code. The implementer restatement matches the task. No new findings.
