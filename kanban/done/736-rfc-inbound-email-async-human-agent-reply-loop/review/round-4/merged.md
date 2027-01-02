# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 6b6f19d503913164f781564917087cd0a4963d41..9c7890bfc29d0b148a1371b429f95a349fd9feab
- Round: 4
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 10 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:271

The original ballots represented only Grok. The independent Claude ballot, session, revised tally and dissent resolutions remain recorded.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/inbound-reply-trust-application.cs:64

Attribution previously allowed aligned DKIM without DMARC. Both passing verdicts are required and independently tested.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/verified-principal-email-application.cs:19

Credentials previously lacked principal identity. The credential carries PrincipalId, issuance is internal and a different principal with the same address fails binding.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/inbound-reply-trust-application.cs:135

A consumed weaker disposition previously suppressed stronger evidence. Reconciliation permits strictly higher dispositions without repeating consumed effects, with regression coverage for both arrival orders.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:360

Recovery now requires durable retrieval work before acknowledgment and independent restart retrieval. Cursor advancement remains subject to attachment durability.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md:42

The evidence matrix directly covers the identity credential model and feedback attachment storage boundaries.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-rfc-inbound-email-async-human-agent-reply-loop/work.md:46

The previous validation record omitted generated-app smoke after mail extraction. The updated record and template smoke log confirm full SmokeDefault success and a warning-free SmokeNoPostgres build on the revised tree.

### M8 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/to-do/736-003-store-a-verified-principal-email-that-profile-cannot-mint/task.md:7

The issuer and production ceremony previously targeted incompatible assemblies. Decision 3 and children 736-001 and 736-003 place both in TimeWarp.Mail.Inbound, retain internal issuance and require compilation checks for allowed and forbidden callers.

### M9 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/inbound-reply-trust-application.cs:159

Token binding previously omitted the original recipient. The trust function checks the stored recipient digest against the aligned sender. Tests reject a newly verified address on the same principal for both NamedAction and ThreadText.

### M10 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/inbound-reply-trust-application.cs:183

The token row stored a hash while the trust function expected a raw address. Decisions 2 and 3, child 736-002 and TokenIsBound now use the same canonical recipient digest. Regression tests cover matching and mismatching digests, raw addresses, malformed length, domain case and local-part case.

## Reviewer summary

Round 4 review is clean. All ten findings are fixed. The recipient hash contract now agrees across the RFC, child task, implementation and regression tests. Recorded validation confirms a warning-free build, 17 passing trust tests, successful audit, full SmokeDefault smoke and a successful SmokeNoPostgres build. I reviewed the recorded results without rerunning gates and updated work.md with the disposition.
