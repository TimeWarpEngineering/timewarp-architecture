# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 58ff744cb5751b27898026fe3a4de1007eafe089..fb5371ca50ea469325cb7be55039058461e53260
- Round: 3
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 8 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:133

Violation resolved. The survivor now discovers retries and leases committed after startup through a 15-minute discovery read. Child 728-001 requires a two-replica writer-exit test using TimeProvider.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:56

Violation resolved. Reclaiming an expired lease at attempt 7 atomically marks the row dead, clears ownership, and prevents dispatch. Child 728-001 requires crash-only exhaustion coverage.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:33

Violation resolved. Ambiguous commits use transaction-outcome verification equivalent to PostgresSave.ExecuteAsync. Only confirmed aborts replay, and dispatch verifies current ownership. Child 728-001 requires lost-commit-reply coverage.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:101

Violation resolved. Pending cancellation and leased cancellation requests have separate predicates. Heartbeats signal cooperative cancellation, and conditional terminal updates resolve completion races. Children 728-001 and 728-004 require corresponding tests.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:37

Violation resolved. Claims filter supported type-and-version pairs, leaving unsupported payloads for capable workers. Child 728-001 requires a mixed-version claim test.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/728-rfc-durable-background-jobs-scheduling-distributed-locks/work.md:43

Violation resolved. The validation record covers successful SmokeDefault and SmokeNoPostgres builds, the generated skill inventory, and matching copies of the skill in both generated applications.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:131

Violation resolved. Deadline minima use the same supported pairs as claims. An unsuccessful claim replaces expired job deadlines with future eligible minima. Child 728-001 requires an overdue unsupported job beside a future supported retry.

### M8 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/to-do/728-001-add-the-postgres-job-queue-and-worker/task.md:24

Violation resolved. Queue-only startup and discovery read job deadlines without accessing jobs.schedules. Child 728-002 adds schedule discovery after its migration. The queue-only startup test explicitly excludes that table.

### M9 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:135

Violation. A worker can load a pending job due now and an unpaused schedule due one minute later. If another replica cancels the job before the claim, both replacement job minima are absent. The new rule explicitly makes discovery the next wake, delaying the known schedule by up to 15 minutes and potentially skipping an occurrence under the skip policy. Preserve or refresh the schedule minimum when replacing the set, and choose discovery only when no earlier job or schedule deadline remains. Align Decision 4 and add a 728-002 test for an empty claim with a nearer schedule deadline.

## Reviewer summary

Round 3 verified that M1–M8 are fixed. One new bug remains in the worker’s empty-claim rule, which can delay a known schedule until the next discovery read. The original task and implementer restatement agree. Recorded build, skill lint, template smoke, and audit results passed. No gates were rerun. Updated work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M9
