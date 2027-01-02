# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 81b04cfe0164dd892d116a7512559fa3c439677f..009f47d47d2cdc8e0a8f8da9da371372e186377b
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/tools/dev-cli-tests/release-packages-tests.cs:72

Violation in round 1: the packable TimeWarp.Mail.Inbound.Resend project was missing from the exact release-package list. Fixed in 239ae5ee9 by adding the id to the expected list and removing the duplicated count. The assertion is still an exact set match. This round's change does not touch the test and adds no packable project.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-004-add-the-resend-inbound-webhook-adapter/work.md

Round 1: one validation command was recorded as the literal text `undefined`. Fixed: work.md gives the exact ./bin/dev test command and a result for each selected file. The new CI fix pass 4 section also records its exact command and results.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail-inbound-resend/resend-inbound-module.cs:6

Opportunity in round 2: the module's Design region told hosts that IResendInboxHandler supplies their stored reply bindings, although InboundInbox owns them. Fixed in 78060ef5c. This round updates the region again to match the new code: sender addresses are confirmed through PrincipalEmailVerification, and the handler only authorizes named actions and applies effects idempotently. That matches the two members left on the interface.

## Reviewer summary

Round 4 review of 009f47d47, effort 1, general axis. The scope was the change since round 3 (34a686303): CI fix pass 4, which is two product commits plus kitchen files. I found no new issues. M1, M2 and M3 stay fixed, so the disposition is clean.

CI run 53273908863 failed on two Resend replay tests. CI tests the PR merged with master, and #958 had just landed there. After #958 the shared inbox resolves the verified sender itself from a stored mailbox confirmation and overwrites whatever the adapter supplied. The tests were still supplying a credential through the handler, so the replies were no longer attributed.

The fix brings in #958 and removes the adapter's own sender lookup, which no longer had any effect. The tests now confirm the mailbox through the real code ceremony, and a new test shows that an unconfirmed sender gets browser confirmation instead of a named action. No assertion was loosened.

The #958 commit is a copied patch, not a merge. I compared it with the landed change and the source and test lines are identical. A read-only test merge with origin/master as last fetched had no conflicts and left only this task's own changes.

I ran no build, tests or audit. The implementer recorded a clean build, three passing mail test files and an audit with 0 failures. The PostgreSQL inbox and architecture tests were not rerun in this pass. They depend only on code already landed in #958, so I leave them to CI. PR #959 showed no CI checks when I looked, so CI still has to go green on this head before merge.

The implementer restatement matches the task, so there is no misread to record. I updated the Review disposition in work.md to round 4 and left it unstaged for the host.
