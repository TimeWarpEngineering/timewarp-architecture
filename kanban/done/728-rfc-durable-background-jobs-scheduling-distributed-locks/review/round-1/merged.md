# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8857c6598e96fbdc05a9ecca0ac4f771d22741e2..5f687af60de9f907dba76e12cea45754b4b655d0
- Round: 1
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 6 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:83

Violation. A failed job returns to pending with a future next_run_at and clears its lease. With no schedule, subsequent enqueue, or restart, the specified wake sources leave that retry asleep indefinitely. Include the earliest pending job deadline in the worker delay, recompute it after state changes and startup, and document how a surviving replica discovers work after another replica exits. Update Decision 4 and child 728-001. Require a test where a lone failed job retries without another enqueue or database polling.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:47

Violation. Reclaiming an expired lease at attempt 7 increments the counter to 8 but the binding SQL still sets leased and returns the row for dispatch. Repeated crashes can continue past the promised quarantine ceiling. Atomically transition exhausted claims to dead, clear ownership, and exclude them from dispatch. Align Decision 3 and child 728-001 and require a crash-only exhaustion test.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:33

Violation. A missing claim token does not prove an ambiguous commit aborted. The transaction may still be committing, or another worker may have reclaimed the row and replaced its token. Replaying the claim can lease a second job. Use the existing PostgresSave.ExecuteAsync transaction-outcome verification or equivalent, replay only confirmed aborts, and verify current ownership before dispatch. Update Decision 3 and child 728-001 with a lost-commit-reply test following postgres-save-retry-tests.cs.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:59

Violation. The universal cancellation predicate requires leased status and worker credentials, while the admin contract permits cancelling pending rows, which have neither. A leased handler also needs a defined way to observe operator cancellation. Separate the operator's conditional pending cancellation and leased cancellation request from worker-owned transitions. Define how the heartbeat signals cooperative cancellation and how completion races resolve. Align children 728-001 and 728-004 and require tests for pending cancellation and cancellation racing completion.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:38

Violation. During an overlapping deployment, an older worker recognizes a job's type name even when its payload version is newer. The claim filter can therefore dispatch an unsupported payload or quarantine work that the new revision can process. Define supported type-and-version pairs or an explicit compatibility rule, and leave unsupported newer versions available to capable workers. Update Decision 3 and child 728-001 and require a mixed-version claim test.

### M6 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/728-rfc-durable-background-jobs-scheduling-distributed-locks/work.md:28

Violation. The validation record covers build, skill lint, and audit, but this change ships a new skill, modified template source comments, and a template version bump. The repository requires template-smoke when generated output changes, and the task expressly preserves SmokeNoPostgres. Record the applicable template-smoke results for SmokeDefault and SmokeNoPostgres, including any failures or concrete blockers. Keep this generated-output check in the implementation validation record.

## Reviewer summary

Reviewed the RFC, three ballots, authoritative guidance, four child tasks, and recorded validation. The original task and implementer restatement agree. Six findings require a fix pass. The recorded build, skill lint, and audit passed, but generated-template smoke coverage is missing. No gates were rerun. Recorded the review disposition in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1 M2 M3 M4 M5 M6
