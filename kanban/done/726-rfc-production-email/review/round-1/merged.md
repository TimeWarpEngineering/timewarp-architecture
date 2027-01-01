# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f6634fcdcf13977cca0a3743e65b297ca6f43711..c7533136b930737953b96fe1e2f448b9abf7755c
- Round: 1
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/platform/mail/email-message-application.cs:46

Violation. The new guard promises one addr-spec and rejection of whitespace, but checks only comma, semicolon, ASCII space and tab after the CR/LF check. The profile domain's BePlausibleEmail accepts malformed values such as a@b@example.com and embedded nonbreaking whitespace, which the constructor still accepts. Validate one bare address and reject all prohibited whitespace. Add constructor tests for malformed addresses and non-ASCII whitespace alongside the existing separator tests.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/726-rfc-production-email/rfc/rfc.md:297

Violation. Decision 4 and child 726-002 omit unsubscribe headers when the durable key ring or HTTPS public origin is unavailable, without refusing live Announcement or Lifecycle delivery in that state. The resolved fence explicitly permits allowlisted live delivery on memory-backed hosts. This leaves a path to send non-transactional mail without the required one-click mechanism. Require refusal before transport when neither a working application endpoint nor verified provider-managed unsubscribe handling is available. Carry that requirement into the child checklist and test both missing prerequisites.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/726-rfc-production-email/work.md:53

Violation. The branch changes shipped template source and its co-located test, but the validation record covers only the repository build, two targeted tests and audit. The repository requires template smoke when template output changes. Run and record ./bin/dev template-smoke, including SmokeDefault and SmokeNoPostgres outcomes, and retain that command in How to validate.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/726-rfc-production-email/work.md:39

Opportunity. The supplied smoke command checks the former to-do folder, while the RFC is already under in-progress. The RFC Host field and all three child task references repeat the stale path. Locate the parent by task ID across kanban columns or use a stable reference so validation and child lookup survive the move to done. Verify that the documented lookup resolves exactly one RFC.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/726-rfc-production-email/rfc/rfc.md:320

Opportunity. The binding extraction guidance says TimeWarpStampPlatformPins rewrites only pins on PlatformPinIncludeFragments. The template project at lines 117–121 replaces every matching Version property reference in the props text. The fragment list controls smoke validation instead. Correct the resolution and explicitly require child 726-001 to add the TimeWarp.Mail PackageVersion using $(TimeWarpPlatformVersion), alongside the existing matcher and count updates. Keep the platform-pin tests as the regression check.

## Reviewer summary

Reviewed task 726 against the original specification and matching implementer restatement. The RFC covers all six decisions and records three ballots. Three bugs and two suggestions require a fix pass. The recorded build, targeted tests, and audit passed, but template smoke evidence is missing. I updated the review disposition in work.md and left it unstaged. No gates were rerun.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
