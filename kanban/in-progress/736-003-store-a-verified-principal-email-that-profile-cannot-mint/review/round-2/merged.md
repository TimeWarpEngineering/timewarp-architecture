# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 9859b0647c45521361700c64c89ea1402c6de0d4..d7fecc3556f35bd7c51fc8571190317530a3365d
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:171

Violation, now fixed. The new ProjectReference from timewarp-mail-inbound to timewarp-mail was an edge the architecture package model refused (PK010), so the conformance test failed. Commit 2103e9c7a adds new("MailInbound", "Mail", MailVerificationBasis). Its basis says the task 736-003 ceremony sends codes through the outbound IEmailSender port, which matches principal-email-verification.cs. This is a deliberate contract change with a stated reason, not a silenced check. Results record `./bin/dev test --project architecture-conformance-tests --filter-class Solution_Given_` passing after the fix.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/inbound-mail-module.cs:2

Opportunity, now fixed. Two Purpose regions no longer described their files. inbound-mail-module.cs now says the inbox works without outbound mail and that address verification requires a registered IEmailSender. postgres-inbox-store.cs now lists the verification challenge and ceremony rows. Both statements match the code.

## Reviewer summary

Round 2 reviewed the fix delta 9859b0647..d7fecc355. Both round 1 findings are fixed, and I found no new ones. The review is clean.

M1: the architecture package model now allows MailInbound -> Mail. The stated basis is that PrincipalEmailVerification sends its codes through the outbound IEmailSender port, and the code does exactly that. The edge makes no cycle, because timewarp-mail references only timewarp-modules. The implementer's Results record the targeted conformance check passing after the fix.

M2: the inbound module's Purpose region now says the inbox works without outbound mail and that address verification needs a registered IEmailSender. The PostgreSQL store's Purpose region now names the verification challenge and ceremony rows. Both match the code.

The fix changed no runtime behaviour: one allow-list entry with its basis text, and two Purpose regions. The restated goal matches the task, so there is no misread to record. I added the review disposition to Results in work.md and left it unstaged for the host.

I ran no build, tests, audit or hooks this round and relied on the implementer's record. The PostgreSQL restart path is still left to CI by that record.

Follow-up, not a finding: RequestAsync has no rate limit, so whoever adds the in-app endpoint must limit how often a signed-in user can send codes.
