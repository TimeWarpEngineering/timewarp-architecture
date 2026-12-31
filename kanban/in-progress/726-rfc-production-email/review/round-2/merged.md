# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c7533136b930737953b96fe1e2f448b9abf7755c..cd06bf62ba77bd5aebcfb24e6797a87f90da854c
- Round: 2
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/mail/email-message-application.cs:44

Violation resolved. The constructor now requires exactly one @ and a dot-atom on each side, rejects Unicode whitespace and malformed addresses, and preserves accepted addresses unchanged. Constructor tests cover malformed recipients and non-ASCII whitespace.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/726-rfc-production-email/rfc/rfc.md:297

Violation resolved. Decision 4 and child 726-002 require refusal before live transport without a working application endpoint or verified provider-managed unsubscribe handling. The new guard tests cover both missing prerequisites, transactional delivery and both allowed unsubscribe paths. The child requires integration tests proving the live sender is never called on refusal.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/726-rfc-production-email/work.md:56

Violation resolved. The validation record includes the template-smoke command, successful SmokeDefault builds and generated test aggregators, and a successful SmokeNoPostgres build with zero warnings and errors.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/726-rfc-production-email/work.md:43

Opportunity addressed. The RFC Host field, validation instructions and all three child tasks use a column-independent lookup. The documented find command returned exactly one RFC in the current worktree.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/726-rfc-production-email/rfc/rfc.md:322

Opportunity addressed. Decision 6 and child 726-001 now require the TimeWarp.Mail PackageVersion using $(TimeWarpPlatformVersion) and distinguish unconditional property-reference replacement in the stamp target from the fragment list and count used for smoke validation. Platform-pin tests remain the regression check.

## Reviewer summary

Round 2 is clean. All five earlier findings are fixed, with no new findings. The recorded build, targeted tests, audit, SmokeDefault and SmokeNoPostgres checks passed. I verified the RFC lookup and platform-pin guidance, recorded the disposition in work.md and left it unstaged. No gates were rerun. Live transport integration remains assigned to child task 726-002.
