# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 59ae478d31bf0da73f36284af6ffac37dfa98006..7e6d6f6693d281d72cfc1017be5f2a9f909f4fea
- Round: 3
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/to-do/749-002-record-role-and-scope-replaces-on-the-audit-trail/task.md:12

Violation resolved. The RFC, skill and child acceptance criteria distinguish two successful serialized role replacements from two aggregate writers using the same original version. The second role replacement reads its before values under the lock, while the stale aggregate writer rolls back without an audit row.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-audit-trail/SKILL.md:84

Violation resolved. The server mints one correlation ID per originating transaction independently of distributed tracing. Enqueue and retries preserve it. The acceptance case requires two transactions sharing a trace to retain distinct correlations and correctly linked worker rows after job deletion.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-audit-trail/SKILL.md:98

Violation resolved. History, search, export and as-of reconstruction have explicit permissions. Joined records require domain authorization, and child acceptance cases cover denied and cross-tenant reads.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-audit-trail/SKILL.md:139

Violation resolved. Financial 019 must avoid persisted references to mutable rules. The Financial pilot reconstructs and reverses a posting using immutable revision A and its source-document hash after replacement with B.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/to-do/749-003-copy-the-caller-onto-a-durable-job-at-enqueue/task.md:13

Opportunity resolved. Scheduled dispatch overwrites payload schedule identity from jobs.schedules.id, distinguishes occurrence job identity from audit causation, and requires retry and later-occurrence coverage.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/749-rfc-shared-application-audit-trails-and-historical-change-tracking/work.md:75

Opportunity resolved. Smoke instructions locate the RFC and child cards independently of their kanban columns. The RFC host reference survives task moves, and the implementer recorded a successful smoke run.

## Reviewer summary

Round 3 is clean. All four bugs and two suggestions are fixed. The revised guidance distinguishes serialized role replacements from stale aggregate writes and assigns a separate audit correlation ID to each originating transaction. Reviewed the recorded passing build, skill lint, audit and smoke checks without rerunning them. Recorded the disposition and clarified the correlation terminology in work.md. Runtime implementation and tests remain with the child tasks.
