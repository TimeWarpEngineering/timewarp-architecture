# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 72caee2f9b7bfa99881ceeb526c847c902c1f949..78d910378a5256d13f3726f65a193063228857ef
- Round: 2
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 6 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:271

Violation. The original ballots represented only Grok. The fix records a separate Claude Sonnet ballot, model and session, updates the tally, and resolves dissent across all six decisions.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/inbound-reply-trust-application.cs:39

Violation. Attribution previously allowed aligned DKIM without DMARC. Decide now requires both passing verdicts, the RFC and adapter instructions agree, and tests independently cover missing, unavailable, gray, failed and passing DMARC.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/verified-principal-email-application.cs:19

Violation. Credentials previously lacked principal identity and callers supplied an independent binding flag. The credential now carries PrincipalId, issuance is internal with a private constructor, and Decide compares the token principal against the credential. Tests reject a different principal with the same address. Same-assembly access remains explicitly documented, with the extraction boundary tracked in M8.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:367

Violation. A mailbox copy can produce BrowserConfirmation and reach Consumed before the webhook arrives. The specified terminal state then prevents the valid NamedAction from running. The same problem applies when a tokenless webhook rejection is consumed before the mailbox proposal arrives. Reconcile only proves order independence when both deliveries are already present. Define which dispositions can finalize an effect and allow later stronger evidence to complete an outstanding action without repeating an executed effect. Update 736-001 and test consumption between arrivals in both orders.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:359

Violation. Recovery previously relied on another webhook and excluded Consumed from cursor advancement. The resolution and children now require durable RetrievePending work before acknowledgment, independent restart retrieval, and replay from Decided or Consumed subject to attachment durability. Both crash windows appear in the worked example.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:41

Violation. The evidence matrix lacked direct identity and feedback evidence. The added rows agree with Principal's credential model and the feedback attachment store's interface and storage boundaries.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/work.md:48

Violation. Generated-app validation was missing. Results and How to validate now record successful template-smoke runs for SmokeDefault and SmokeNoPostgres, including warning-free builds.

### M8 — Severity: bug — Status: open

- Axis: general
- Location: kanban/to-do/736-003-store-a-verified-principal-email-that-profile-cannot-mint/task.md:7

Violation. Child 736-001 moves VerifiedPrincipalEmail into TimeWarp.Mail.Inbound, while the revised 736-003 requires its production caller to compile in web-application and forbids making Issue public. After the specified move, that caller cannot access the internal method. Define one assembly boundary for the issuer and verification implementation, update both children and Decision 3 consistently, and require a compilation check that verifies the production caller can issue credentials while ordinary host features cannot.

### M9 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/platform/mail/inbound-reply-trust-application.cs:142

Violation. TokenIsBound compares the token principal with the credential principal and the credential address with the aligned sender. It never checks the original token recipient address. A reply from a newly verified address belonging to the same principal can therefore authorize a token issued to a different address. Child 736-002 explicitly checks the stored recipient hash only for rewritten local parts. Require the stored recipient binding on every authentic token path and add a regression test with the same principal, a different verified address and the original token.

## Reviewer summary

Reviewed the round-two delta and recorded the disposition in work.md. Six earlier findings are fixed. Three bugs remain open concerning delivery reconciliation after consumption, credential issuance across assemblies, and recipient-address binding. The implementer recorded successful build, trust tests, template smoke and audit results. Review did not rerun those gates.

## Reviewer detail

fix pass needed for open findings M4, M8, M9
