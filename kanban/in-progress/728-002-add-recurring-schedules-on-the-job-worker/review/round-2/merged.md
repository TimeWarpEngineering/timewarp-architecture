# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 2c2a6c0c190165a32751aafc23d0acaf6621aa70..c7731ce02cfc6155c17e31fce56b70276c0e463e
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:51

Opportunity. JobStore.NextAsync had no callers left and merged the job and schedule minima. Fixed: the method is deleted, ReadDeadlinesAsync is the only deadline read, and a search of source, tests and skills finds no remaining reference.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-store-infrastructure.cs:67

Opportunity. The worker paused an invalid or conflicting schedule without logging anything. Fixed: AdvanceScheduleAsync returns a SchedulePause with the id and reason, and resets it at the start of each retry attempt. JobPump logs it at Error only after PostgresSave has confirmed the commit. Invalid_cron_pauses_without_advancing_and_logs_once covers the invalid row, and the downtime test now asserts the paused row and the conflict message.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-background-jobs/SKILL.md:121

Opportunity, documentation drift. The shipped skills described the worker before schedules existed. Fixed: tw-background-jobs and the aca-neon deploy reference now describe the combined deadline read, the migration probe before it, schedules advancing before claims, the one-minute skip window, and the pause rule. The no-table startup proof is replaced. The text matches the code, and no stale passage remains in either file. The implementer recorded a passing dev lint-skills run.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/postgres-db-context-infrastructure.cs:14

Opportunity. Two Design regions did not cover the schedule behavior. Fixed: the PostgresDbContext region explains why jobs.schedules is a shared-type table without IAggregateRoot tracking. The JobPump region states that due schedules advance before claims, and that an empty claim filters only the job minima while the schedule minimum is always read again.

## Reviewer summary

Round 2 review of task 728-002 at c7731ce02. I reviewed the changes since round 1. All four earlier findings are fixed, I found nothing new, and the disposition is clean.

- M1: JobStore.NextAsync is deleted and nothing in source, tests or skills refers to it.
- M2: When the worker pauses a bad or conflicting schedule, it now logs an Error with the schedule id and reason after the transaction commits. Tests cover an invalid cron and an occurrence conflict.
- M3: Both shipped skill documents now describe the single combined deadline read, the migration check before it, the one-minute skip window and the pause rule.
- M4: The Design regions now state that schedules advance before job claims, how an empty claim is filtered, and why jobs.schedules is a shared-type table.

I ran no build, tests, lint or audit. The implementer's record for the fix pass reports a build with zero warnings and errors, 18 passing job tests with zero skips, a passing skill lint, and an audit with zero failures and six warnings. That record mentions no template smoke run, so CI has to cover it. The branch was 5 commits behind master when I started.

The goal restatement matches the task, so I recorded no misread. I added the round 2 disposition to work.md and left it unstaged for the host.
