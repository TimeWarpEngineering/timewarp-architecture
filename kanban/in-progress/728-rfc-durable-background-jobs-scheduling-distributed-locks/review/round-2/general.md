# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5f687af60de9f907dba76e12cea45754b4b655d0..58ff744cb5751b27898026fe3a4de1007eafe089
- Round: 2
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: skills/tw-background-jobs/SKILL.md:133

Violation. The local retry deadline is fixed, but a surviving replica that started before another replica committed a retry or lease cannot discover that work after the writer exits. With no subsequent enqueue or restart, recovery can stall indefinitely. Define a discovery mechanism compatible with the idle constraint, align Decision 4 and child 728-001, and require a two-replica test where the writer exits after the survivor's startup read.

### M2 — Severity: bug — Status: fixed

- Location: skills/tw-background-jobs/SKILL.md:56

Violation resolved. Reclaiming an expired lease at attempt 7 now atomically marks the row dead, clears ownership, and excludes it from dispatch. Child 728-001 requires crash-only exhaustion coverage.

### M3 — Severity: bug — Status: fixed

- Location: skills/tw-background-jobs/SKILL.md:33

Violation resolved. Ambiguous commits now use transaction-outcome verification equivalent to PostgresSave.ExecuteAsync. Only confirmed aborts replay, and dispatch verifies current ownership. Child 728-001 requires lost-commit-reply coverage.

### M4 — Severity: bug — Status: fixed

- Location: skills/tw-background-jobs/SKILL.md:101

Violation resolved. Pending cancellation and leased cancellation requests have separate operator predicates. Heartbeats signal cooperative cancellation, and conditional terminal updates resolve completion races. Children 728-001 and 728-004 require corresponding tests.

### M5 — Severity: bug — Status: fixed

- Location: skills/tw-background-jobs/SKILL.md:37

Violation resolved. Claims now filter supported type-and-version pairs, leaving unsupported payloads untouched for capable workers. Child 728-001 requires a mixed-version claim test.

### M6 — Severity: bug — Status: fixed

- Location: kanban/in-progress/728-rfc-durable-background-jobs-scheduling-distributed-locks/work.md:41

Violation resolved. The validation record includes successful SmokeDefault and SmokeNoPostgres runs. The generated-content check requires the new skill, and both generated copies match the source.

### M7 — Severity: bug — Status: open

- Location: skills/tw-background-jobs/SKILL.md:129

Violation. The startup minima include unsupported pending jobs and leased rows even though the claim filters supported pairs. During a mixed-version rollout, an overdue unsupported row can keep the earliest deadline in the past while every claim returns nothing. The specified no-refresh behavior can repeatedly wake the worker or prevent it from discovering a later eligible deadline. Compute minima over eligible pairs and define how an expired deadline is replaced after an unsuccessful claim. Align Decision 4 and child 728-001 and require a test with an overdue unsupported job and a future supported retry.

### M8 — Severity: bug — Status: open

- Location: kanban/to-do/728-001-add-the-postgres-job-queue-and-worker/task.md:24

Violation. Child 728-001 requires startup to read all three minima, including the schedule instant, but child 728-002 depends on 728-001 and creates jobs.schedules. The queue worker cannot query that table before its migration exists. Limit 728-001 to pending and lease deadlines, add schedule discovery in 728-002, and require the queue-only startup test to pass before the schedule migration.

## Reviewer notes

Reviewed the round-one fix delta against all six earlier findings, the original task, and its matching restatement. Checked the claim SQL, PostgresSave recovery semantics, cancellation predicates, mixed-version eligibility, worker deadlines, child dependencies, generated-skill inventory, and recorded gates. Five earlier findings are resolved. Survivor recovery, deadline eligibility, and the queue-only startup contract require another fix pass.
