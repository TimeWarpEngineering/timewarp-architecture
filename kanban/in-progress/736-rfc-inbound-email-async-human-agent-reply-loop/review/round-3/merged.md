# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 78d910378a5256d13f3726f65a193063228857ef..6b6f19d503913164f781564917087cd0a4963d41
- Round: 3
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 8 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:271

The original ballots represented only Grok. The independent Claude ballot, session, revised tally and dissent resolutions remain recorded.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/inbound-reply-trust-application.cs:39

Attribution previously allowed aligned DKIM without DMARC. Both passing verdicts are now required, with independent regression coverage.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/verified-principal-email-application.cs:19

Credentials previously lacked principal identity. The credential now carries PrincipalId, issuance is internal, and the trust function rejects a different principal with the same address.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/inbound-reply-trust-application.cs:115

A consumed weaker disposition previously suppressed stronger evidence. Reconciliation now permits strictly higher dispositions without repeating consumed effects. Decision 5, child 736-001 and the regression tests cover consumption between arrivals in both orders.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:359

Recovery now requires durable retrieval work before acknowledgment and independent restart retrieval. Cursor advancement after consumption remains subject to attachment durability.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:41

The evidence matrix now directly covers the identity credential model and feedback attachment storage boundaries.

### M7 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/work.md:78

Violation. The current validation record removed the earlier generated-app smoke results and explicitly says template smoke was skipped. The intervening merge extracted TimeWarp.Mail and changed generated-app package wiring, while the trust contracts and tests also changed. Run ./bin/dev template-smoke on the updated tree and record the SmokeDefault and SmokeNoPostgres outcomes in Results and How to validate.

### M8 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/to-do/736-003-store-a-verified-principal-email-that-profile-cannot-mint/task.md:7

The issuer and production ceremony previously targeted incompatible assemblies. Decision 3 and children 736-001 and 736-003 now place both in TimeWarp.Mail.Inbound, retain internal issuance and require positive and negative compilation checks.

### M9 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/inbound-reply-trust-application.cs:159

The original token recipient was previously absent from the binding decision. TokenIsBound now checks the recipient against the aligned sender, and regression tests reject a newly verified address on the same principal for both NamedAction and ThreadText. The separate storage representation mismatch is tracked in M10.

### M10 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/platform/mail/inbound-reply-trust-application.cs:169

Violation. Decision 2 and child 736-002 store a recipient addr-spec hash, but Decision 3 and TokenIsBound expect the original address and compare it directly with the aligned From string. Passing the stored hash cannot satisfy that comparison. Define one representation across the token row, trust contract and RFC. Either compare the stored hash with a consistently normalized and hashed sender address or explicitly store and pass the original address. Add matching and mismatching tests using the actual persisted representation.

## Reviewer summary

Reviewed the round 3 delta and recorded the disposition in work.md. Eight bugs are fixed. Two remain open concerning generated-app validation and the recipient hash contract. The implementer recorded a warning-free build, five passing test runfiles and a successful audit. Review did not rerun those gates.

## Reviewer detail

fix pass needed for open findings M7, M10
