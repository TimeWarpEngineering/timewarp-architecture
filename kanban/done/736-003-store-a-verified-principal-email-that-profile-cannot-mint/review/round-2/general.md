# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 9859b0647c45521361700c64c89ea1402c6de0d4..d7fecc3556f35bd7c51fc8571190317530a3365d
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:171

Violation, now fixed. The new ProjectReference from timewarp-mail-inbound to timewarp-mail was an edge the architecture package model refused (PK010), so the conformance test failed. Commit 2103e9c7a adds new("MailInbound", "Mail", MailVerificationBasis). Its basis says the task 736-003 ceremony sends codes through the outbound IEmailSender port, which matches principal-email-verification.cs. This is a deliberate contract change with a stated reason, not a silenced check. Results record `./bin/dev test --project architecture-conformance-tests --filter-class Solution_Given_` passing after the fix.

### M2 — Severity: nit — Status: fixed

- Location: source/libraries/timewarp-mail-inbound/inbound-mail-module.cs:2

Opportunity, now fixed. Two Purpose regions no longer described their files. inbound-mail-module.cs now says the inbox works without outbound mail and that address verification requires a registered IEmailSender. postgres-inbox-store.cs now lists the verification challenge and ceremony rows. Both statements match the code.

## Reviewer notes

Reviewed the fix delta since round 1 (9859b0647..d7fecc355): the package model entry, the two Purpose regions, and the updated Results. Also reread the inbound module, the verification ceremony, the start of the PostgreSQL store and the project references around them.

M1: the allowed edge matches the actual project reference and has a specific, true basis. timewarp-mail references only timewarp-modules, so there is no cycle. The recorded conformance run covers the change.

M2: both regions now describe what the files do. The module resolves IEmailSender only when PrincipalEmailVerification is created, so the claim that the inbox works without outbound mail holds.

The delta changes no runtime behaviour and weakens no check. The goal restatement matches the task. Results cover the build, mail-inbound tests, audit and conformance check, and leave the PostgreSQL restart path to CI. Concluded clean, with no new findings.
