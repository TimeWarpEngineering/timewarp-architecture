# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: b8aa1e20f370885f4e7c111617e3ae93bf8e4fb4..59ae478d31bf0da73f36284af6ffac37dfa98006
- Round: 2
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: kanban/to-do/749-002-record-role-and-scope-replaces-on-the-audit-trail/task.md:12

Violation. The revised design correctly distinguishes identity allocation and transaction start from commit order, but the child requires overlapping role replacements never to both commit. TrySetRoleIdsAsync acquires the table lock, checks canWrite and replaces the assignments. A second valid writer can wait, acquire the lock and commit after the first. Likewise, aggregate concurrency rejects stale versions, not every overlapping transaction. Correct the RFC, skill and acceptance criteria to test two successful serialized replacements with consecutive before/after values, and separately test two aggregate writers using the same original version with one stale-write rollback.

### M2 — Severity: bug — Status: open

- Location: skills/tw-audit-trail/SKILL.md:84

Violation. The new required correlation column and enqueue propagation address retention, but Activity.Current.TraceId identifies a distributed trace that can span multiple server transactions. The skill explicitly accepts inbound traceparent. Separate requests sharing a trace therefore receive the same purported server-assigned transaction correlation, making their worker effects ambiguous after pruning. Mint and retain one server-controlled correlation ID per originating transaction, copy it through enqueue and retries, and keep the trace ID separate if useful. Add an acceptance case with two transactions sharing a trace that retain distinct correlations and correctly linked worker rows.

### M3 — Severity: bug — Status: fixed

- Location: skills/tw-audit-trail/SKILL.md:98

Violation resolved. The guidance now defines history, search, export and as-of permissions, requires domain authorization for joined records, and excludes unauthorized tenant and deployment-global rows. Task 749-001 includes denial and isolation acceptance cases.

### M4 — Severity: bug — Status: fixed

- Location: skills/tw-audit-trail/SKILL.md:139

Violation resolved. The RFC and skill specify the Financial 019 check against persisted references to mutable rules and the pilot that reconstructs and reverses a posting using immutable revision A and its source-document hash after replacement with B. Implementation remains in Financial.

### M5 — Severity: suggestion — Status: fixed

- Location: kanban/to-do/749-003-copy-the-caller-onto-a-durable-job-at-enqueue/task.md:13

Opportunity resolved. Scheduled dispatch now overwrites payload schedule identity from jobs.schedules.id, distinguishes the occurrence job ID from audit causation, and requires tests for retries and later occurrences.

### M6 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/749-rfc-shared-application-audit-trails-and-historical-change-tracking/work.md:75

Opportunity resolved. The smoke instructions locate the RFC and child cards independently of their kanban columns. The RFC Host reference also survives task moves, and the implementer recorded a successful smoke run.

## Reviewer notes

Reviewed the fix delta, original task, goal restatement, previous findings, revised RFC and skills, implementation children, and recorded validation. Checked the role-write guard and aggregate concurrency convention against the revised ordering claims. Access control, Financial pilot coverage, scheduled causation and validation paths are resolved. The remaining ordering and correlation defects require another fix pass. The earlier access-requirement misread is already recorded under Learnings.
