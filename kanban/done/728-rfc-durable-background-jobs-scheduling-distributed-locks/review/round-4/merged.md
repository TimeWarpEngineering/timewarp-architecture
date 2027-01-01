# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: fb5371ca50ea469325cb7be55039058461e53260..18e63c65a40aced0e50c3a55c28cf0dcd3e7472f
- Round: 4
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 9 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:133

Violation resolved. A surviving replica discovers retries and leases committed after startup through the 15-minute discovery read. Child 728-001 requires a two-replica writer-exit test.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:56

Violation resolved. Reclaiming an expired lease at attempt 7 atomically marks the job dead, clears ownership, and prevents dispatch. Child 728-001 requires crash-only exhaustion coverage.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:33

Violation resolved. Ambiguous commits require transaction-outcome verification. Only confirmed aborts replay, and dispatch verifies current ownership. Child 728-001 requires lost-commit-reply coverage.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:101

Violation resolved. Pending cancellation and leased cancellation requests use distinct predicates. Heartbeats signal cooperative cancellation, and conditional terminal updates resolve completion races. Children 728-001 and 728-004 require coverage.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:37

Violation resolved. Claims filter supported type-and-version pairs, leaving unsupported payloads for capable workers. Child 728-001 requires a mixed-version claim test.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/728-rfc-durable-background-jobs-scheduling-distributed-locks/work.md:43

Violation resolved. The validation record covers successful SmokeDefault and SmokeNoPostgres builds, the generated skill inventory, and matching skill copies in both generated applications.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:131

Violation resolved. Deadline minima use the supported pairs that claims accept. An unsuccessful claim replaces expired job deadlines with future eligible minima. Child 728-001 requires an overdue unsupported job beside a future supported retry.

### M8 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/to-do/728-001-add-the-postgres-job-queue-and-worker/task.md:24

Violation resolved. Queue-only startup and discovery use job deadlines without reading jobs.schedules. Child 728-002 adds schedule discovery after its migration. The queue-only startup test excludes that table.

### M9 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:135

Violation resolved. When another replica cancels a pending job before claim, the schedule-aware worker refreshes the earliest unpaused schedule alongside the replacement job minima. It wakes for the nearest deadline even when both job minima are absent. Decision 4 and child 728-002 agree, and the child requires a TimeProvider test proving that a schedule due one minute later still enqueues its occurrence under the skip policy.

## Reviewer summary

Round 4 is clean. All nine findings are fixed. The revised guidance preserves a nearer schedule after an empty job claim, and child 728-002 requires a regression test for the cancellation race. The original task and implementer restatement agree. Recorded build, skill lint, template smoke, and audit results passed. No gates were rerun. The review disposition is recorded in work.md and left unstaged.
