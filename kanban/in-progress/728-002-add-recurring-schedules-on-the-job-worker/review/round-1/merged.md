# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9b63417b6ad7fad9f448d6bdc041af45e9292196..2c2a6c0c190165a32751aafc23d0acaf6621aa70
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:51

Opportunity. The change leaves JobStore.NextAsync dead. Trigger (produced): JobPump was its only caller and now calls ReadDeadlinesAsync. A search of source and tests finds no other use, and the method is not on IJobStore. Impact: a public method remains that merges the job and schedule minima. A future caller could claim jobs on a schedule deadline, which is the mistake the Deadlines record prevents. Fix: delete NextAsync and keep ReadDeadlinesAsync as the one deadline read. Recurrence: none needed after the deletion.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:86

Opportunity. The worker pauses a schedule silently. Trigger (produced): a schedule row with a mistyped cron, an unknown time zone id, or an occurrence key that already exists. Rows are written as raw SQL today and nothing validates cron or time_zone on insert. AdvanceScheduleAsync catches the exception or sees zero inserted rows, sets paused = true and returns. Nothing is logged and the caught exception is discarded. Impact: the schedule stops permanently, and an operator cannot tell this from a deliberate pause or learn the reason. The Design region relies on operators repairing these rows. Fix: have AdvanceScheduleAsync return the paused schedule id and reason (or the exception), and have JobPump log it with a LoggerMessage at Error beside WorkerError, after the transaction commits. Keep the pause and the unchanged deadline. Recurrence: add a test with an invalid cron row that expects the row paused, next_run_at unchanged and one log entry. No test covers the invalid-row path now.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:129

Opportunity, documentation drift. The shipped skill still describes the worker before this change. Trigger (produced): skills/ ships in every generated app, and agents follow this skill as the binding rule. Line 129 says the worker 'does not read jobs.schedules' and that the schedules task adds it. Line 131 says the startup read is one query for the two job minima and 'the schedule instant is not in that query', but ReadDeadlinesAsync now reads all three in one query. Line 143 asks for proof that the worker starts with no jobs.schedules table, which the migration probe now makes impossible for this build. skills/tw-deploy/references/azure-container-apps-neon.md:292-293 repeats the first claim. The Schedules section also omits behavior this change decided: skip has a one-minute on-time window, and an invalid or conflicting row is paused with its deadline kept. Impact: an agent in a generated app is told the opposite of what the code does. Fix: update those passages in both files to describe the combined read and the migration gate, and add the skip window and pause rule to Schedules. Run dev lint-skills because skills/ changes. Recurrence: judgment prose, so no check is proposed.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/postgres-db-context-infrastructure.cs:11

Opportunity. Two Design regions do not cover the new behavior. The PostgresDbContext region lists the non-aggregate tables and explains jobs.jobs, but not the jobs.schedules shared-type table or why it is not an IAggregateRoot. The JobPump region (job-pump-infrastructure.cs:5) does not say that a due schedule is advanced before any job claim, or that only the job minima are filtered after an empty claim while the schedule instant is always re-read. Impact: the ordering and the unfiltered schedule minimum are the main invariants of this change, and a later edit could break them without seeing a stated rule. Fix: add one sentence to the context region and one or two to the pump region. Recurrence: the empty-claim test guards the behavior, so only the text is missing.

## Reviewer summary

Round 1 review of task 728-002 at 2c2a6c0c1. The recurring schedule work meets every checklist item, and I found no correctness bugs. There are three suggestions and one nit, all open, so this round asks for a fix pass.

What holds up:
- The schedule row is locked FOR UPDATE in the same transaction as the occurrence insert, through PostgresSave.
- A conflicting insert leaves next_run_at alone.
- The missed-run default is once, and downtime produces one job.
- An empty claim filters only the job minima and re-reads the schedule instant.
- The migration probe still runs before jobs.schedules is read.
- No directory-sync schedule was added, and the replica settings are unchanged.

What to fix:
- M1: JobStore.NextAsync has no callers left and should be deleted.
- M2: The worker pauses a bad or conflicting schedule without logging anything.
- M3: Two shipped skill documents still say the worker does not read jobs.schedules.
- M4: Two Design regions do not mention schedules.

I ran no build, tests or audit. The implementer's record reports a clean build, 17 passing job tests with zero skips, and an audit with zero failures. It does not mention a template smoke run, so CI has to cover that. The goal restatement matches the task, so I recorded no misread. I added the review status to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
