# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8857c6598e96fbdc05a9ecca0ac4f771d22741e2..72caee2f9b7bfa99881ceeb526c847c902c1f949
- Round: 1
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 7 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:214

Violation. The three recorded ballots all identify Grok. Separate sessions and reviewer roles do not satisfy the original requirement for different models. Obtain an independent ballot from another model, record its model and session, reconcile dissent, and update the tally and Results. Check distinct model identities before marking the ballot complete.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:300

Violation. Objective invariant 1 requires DMARC pass, but the resolution explicitly accepts aligned DKIM without a DMARC record. InboundReplyTrust.Decision has no DMARC input, so it cannot enforce that invariant. Require both aligned DKIM and the stated DMARC pass before attribution, reconcile the adapter and child instructions, and test missing, gray, failed, and passing DMARC independently of DKIM.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/platform/mail/verified-principal-email-application.cs:24

Violation. The shipped tests demonstrate that any caller can construct a Ceremony and issue a verified address using only strings and a timestamp. Neither the ceremony nor the resulting credential identifies a principal. Decide then accepts an independent RecipientBound boolean and an address match for NamedAction. The contract cannot establish that the verified principal owns the token. Carry the principal identity through verification and token binding, restrict issuance to the verification boundary, and test a mismatched principal with the same address. Keep the production store implementation in its assigned child.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:333

Violation. The worked example delivers one Message-Id by mailbox and webhook, but the resolution permits only one disposition while the trust function produces different dispositions by provenance. A tokenless webhook arriving first can suppress a verified mailbox proposal. A mailbox copy arriving first can suppress a valid webhook action. Define deterministic reconciliation of delivery evidence separately from effect deduplication, update child 736-001, and exercise both arrival orders with and without a token.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:335

Violation. Recovery depends on another webhook delivery to resume an unfinished retrieve after acknowledgment. A crash after the successful acknowledgment can leave the event without a fetched message. The cursor rule also permits advancement only in Decided even though replay can encounter Consumed. Specify durable retrieval work before acknowledgment, independent retry after restart, and state-specific replay through Consumed with attachment durability preserved. Update children 736-001 and 736-004 and walk through crashes after acknowledgment and after consumption.

### M6 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:26

Violation. The required evidence matrix lacks direct evidence from source/libraries/timewarp-identity and features/feedback. Its profile and host-registration rows do not establish the principal credential model or feedback attachment storage boundary. Add verified rows grounded in principals/principal.cs and features/feedback/i-feedback-attachment-blob-store-application.cs, and check the matrix against every source named in the task.

### M7 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/work.md:40

Violation. The recorded validation covers the repository build, targeted runfile, and audit, but the new application files and runfile ship in generated apps. The required template-smoke result is absent, leaving SmokeNoPostgres parity unverified. Run the repository's template-smoke gate and record the generated default and no-postgres outcomes in Results and How to validate.

## Reviewer summary

Round 1 found seven open bugs requiring a fix pass. The RFC and trust implementation leave authentication, principal binding, deduplication, and recovery requirements unresolved. The ballot record, evidence matrix, and template validation also need completion. Reviewed the recorded successful build, trust tests, and audit without rerunning gates. Recorded the disposition and misread in work.md.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7
