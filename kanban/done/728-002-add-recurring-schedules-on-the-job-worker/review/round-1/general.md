# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9b63417b6ad7fad9f448d6bdc041af45e9292196..2c2a6c0c190165a32751aafc23d0acaf6621aa70
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:51

Opportunity. The change leaves JobStore.NextAsync dead. Trigger (produced): JobPump was its only caller and now calls ReadDeadlinesAsync. A search of source and tests finds no other use, and the method is not on IJobStore. Impact: a public method remains that merges the job and schedule minima. A future caller could claim jobs on a schedule deadline, which is the mistake the Deadlines record prevents. Fix: delete NextAsync and keep ReadDeadlinesAsync as the one deadline read. Recurrence: none needed after the deletion.

### M2 — Severity: suggestion — Status: open

- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:86

Opportunity. The worker pauses a schedule silently. Trigger (produced): a schedule row with a mistyped cron, an unknown time zone id, or an occurrence key that already exists. Rows are written as raw SQL today and nothing validates cron or time_zone on insert. AdvanceScheduleAsync catches the exception or sees zero inserted rows, sets paused = true and returns. Nothing is logged and the caught exception is discarded. Impact: the schedule stops permanently, and an operator cannot tell this from a deliberate pause or learn the reason. The Design region relies on operators repairing these rows. Fix: have AdvanceScheduleAsync return the paused schedule id and reason (or the exception), and have JobPump log it with a LoggerMessage at Error beside WorkerError, after the transaction commits. Keep the pause and the unchanged deadline. Recurrence: add a test with an invalid cron row that expects the row paused, next_run_at unchanged and one log entry. No test covers the invalid-row path now.

### M3 — Severity: suggestion — Status: open

- Location: skills/tw-background-jobs/SKILL.md:129

Opportunity, documentation drift. The shipped skill still describes the worker before this change. Trigger (produced): skills/ ships in every generated app, and agents follow this skill as the binding rule. Line 129 says the worker 'does not read jobs.schedules' and that the schedules task adds it. Line 131 says the startup read is one query for the two job minima and 'the schedule instant is not in that query', but ReadDeadlinesAsync now reads all three in one query. Line 143 asks for proof that the worker starts with no jobs.schedules table, which the migration probe now makes impossible for this build. skills/tw-deploy/references/azure-container-apps-neon.md:292-293 repeats the first claim. The Schedules section also omits behavior this change decided: skip has a one-minute on-time window, and an invalid or conflicting row is paused with its deadline kept. Impact: an agent in a generated app is told the opposite of what the code does. Fix: update those passages in both files to describe the combined read and the migration gate, and add the skip window and pause rule to Schedules. Run dev lint-skills because skills/ changes. Recurrence: judgment prose, so no check is proposed.

### M4 — Severity: nit — Status: open

- Location: source/container-apps/web/platform/postgres/postgres-db-context-infrastructure.cs:11

Opportunity. Two Design regions do not cover the new behavior. The PostgresDbContext region lists the non-aggregate tables and explains jobs.jobs, but not the jobs.schedules shared-type table or why it is not an IAggregateRoot. The JobPump region (job-pump-infrastructure.cs:5) does not say that a due schedule is advanced before any job claim, or that only the job minima are filtered after an empty claim while the schedule instant is always re-read. Impact: the ordering and the unfiltered schedule minimum are the main invariants of this change, and a later edit could break them without seeing a stated rule. Fix: add one sentence to the context region and one or two to the pump region. Recurrence: the empty-claim test guards the behavior, so only the text is missing.

## Reviewer notes

I reviewed the full diff from 9b63417b6 to 2c2a6c0c1: cron calculation, deadline read, schedule advance, pump loop, EF model, migration and snapshot, and the tests. I compared it with the task checklist, tw-background-jobs, RFC Decision 4, and the recorded results in work.md.

Correctness: I found no bug.
- Two replicas racing for one schedule are safe. The second waits on FOR UPDATE, rechecks the predicate after the first commits, and finds no due row.
- The retry path goes through PostgresSave, so a lost commit reply does not insert twice.
- The idempotency key is the schedule id plus the due instant in round-trip form.
- A once schedule advances from now(), so it cannot create a backlog or starve job claims.
- Invalid or conflicting rows are paused, so an overdue row cannot spin the loop.
- The migration probe runs before jobs.schedules is read.

Cron: lists, ranges, steps, Sunday as 0 or 7, and the day-of-month and day-of-week OR rule read correctly. In a daylight-saving overlap every ambiguous wall time maps to standard time, so a sub-hourly local schedule has a one-hour gap that day. The RFC chose the BCL conversion and the Design region states it, so this is not a finding.

Skip policy: the worker runs one job at a time, so a handler that runs longer than a minute past a skip deadline causes that occurrence to be dropped. That fits 'must not run late', but M3 asks for the one-minute window to be documented.

Tests: they cover the startup delay, the empty claim with a second connection cancelling the job, once and skip after downtime, conflict without advancing, and both daylight-saving transitions. The invalid-row pause is untested (M2).

Recorded gates: build, 17 job tests and audit are recorded as passing. Template smoke is not mentioned, and CI runs it. I ran no gates and no targeted command.

The goal restatement matches the task. Remaining work is one deletion, one missing log, and stale documentation.
