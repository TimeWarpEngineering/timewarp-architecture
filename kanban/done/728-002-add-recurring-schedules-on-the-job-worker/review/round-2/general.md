# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 2c2a6c0c190165a32751aafc23d0acaf6621aa70..c7731ce02cfc6155c17e31fce56b70276c0e463e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:51

Opportunity. JobStore.NextAsync had no callers left and merged the job and schedule minima. Fixed: the method is deleted, ReadDeadlinesAsync is the only deadline read, and a search of source, tests and skills finds no remaining reference.

### M2 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:67

Opportunity. The worker paused an invalid or conflicting schedule without logging anything. Fixed: AdvanceScheduleAsync returns a SchedulePause with the id and reason, and resets it at the start of each retry attempt. JobPump logs it at Error only after PostgresSave has confirmed the commit. Invalid_cron_pauses_without_advancing_and_logs_once covers the invalid row, and the downtime test now asserts the paused row and the conflict message.

### M3 — Severity: suggestion — Status: fixed

- Location: skills/tw-background-jobs/SKILL.md:121

Opportunity, documentation drift. The shipped skills described the worker before schedules existed. Fixed: tw-background-jobs and the aca-neon deploy reference now describe the combined deadline read, the migration probe before it, schedules advancing before claims, the one-minute skip window, and the pause rule. The no-table startup proof is replaced. The text matches the code, and no stale passage remains in either file. The implementer recorded a passing dev lint-skills run.

### M4 — Severity: nit — Status: fixed

- Location: source/container-apps/web/platform/postgres/postgres-db-context-infrastructure.cs:14

Opportunity. Two Design regions did not cover the schedule behavior. Fixed: the PostgresDbContext region explains why jobs.schedules is a shared-type table without IAggregateRoot tracking. The JobPump region states that due schedules advance before claims, and that an empty claim filters only the job minima while the schedule minimum is always read again.

## Reviewer notes

Reviewed the fix delta 3919746ea..c7731ce02 against M1 to M4, the task checklist, the goal restatement and the recorded results. I read the pump, store, cron parser, PostgresSave and schedule tests in full, and compared the changed skill passages with the code.

The pause reason is safe under retries. It is cleared at the start of each attempt, kept when a lost commit reply is later confirmed as committed, and never logged when the transaction fails. Every exception type that JobCron raises for a bad row is caught and turned into a pause. The deadline stays unchanged on a pause, and the next read excludes the paused row, so the loop does not spin. The new tests check the log entry, the paused flag, the unchanged deadline and that the invalid row enqueues nothing. No assertion was loosened.

All four findings are fixed and there are no new ones. The recorded build, test, lint and audit results cover the delta. I ran no gates and no targeted command.
