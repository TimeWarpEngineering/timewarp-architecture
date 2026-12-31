# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c7533136b930737953b96fe1e2f448b9abf7755c..cd06bf62ba77bd5aebcfb24e6797a87f90da854c
- Round: 2
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/platform/mail/email-message-application.cs:44

Violation resolved. The constructor now requires exactly one @ and a dot-atom on each side, rejects Unicode whitespace and malformed addresses, and preserves accepted addresses unchanged. Constructor tests cover malformed recipients and non-ASCII whitespace.

### M2 — Severity: bug — Status: fixed

- Location: kanban/in-progress/726-rfc-production-email/rfc/rfc.md:297

Violation resolved. Decision 4 and child 726-002 require refusal before live transport without a working application endpoint or verified provider-managed unsubscribe handling. The new guard tests cover both missing prerequisites, transactional delivery and both allowed unsubscribe paths. The child requires integration tests proving the live sender is never called on refusal.

### M3 — Severity: bug — Status: fixed

- Location: kanban/in-progress/726-rfc-production-email/work.md:56

Violation resolved. The validation record includes the template-smoke command, successful SmokeDefault builds and generated test aggregators, and a successful SmokeNoPostgres build with zero warnings and errors.

### M4 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/726-rfc-production-email/work.md:43

Opportunity addressed. The RFC Host field, validation instructions and all three child tasks use a column-independent lookup. The documented find command returned exactly one RFC in the current worktree.

### M5 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/726-rfc-production-email/rfc/rfc.md:322

Opportunity addressed. Decision 6 and child 726-001 now require the TimeWarp.Mail PackageVersion using $(TimeWarpPlatformVersion) and distinguish unconditional property-reference replacement in the stamp target from the fragment list and count used for smoke validation. Platform-pin tests remain the regression check.

## Reviewer notes

Reviewed the delta since round 1 against the original task, matching implementer restatement and recorded validation. Checked recipient parsing and feedback callers, unsubscribe refusal and its tests, the RFC and child requirements, and the template stamping and smoke-validation implementations. All three bugs and both suggestions are resolved. The remaining live-sender integration belongs to the explicitly scoped child task.
