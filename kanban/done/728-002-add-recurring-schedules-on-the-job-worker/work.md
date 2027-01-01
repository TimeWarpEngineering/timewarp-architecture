## Session

Fri Jan  1 21:46:17 UTC 2027
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-01T21:56:39Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session fed3a1d5-9349-4359-ac72-866ae0414e4a, max-turns 200, artifacts verdict.json — 2027-01-01T22:00:03Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-01T22:06:53Z

## Goal (implementer restatement)

Add recurring schedules on the worker from 728-001. The binding rules are `skills/tw-background-jobs`, Decision 4. Locate `rfc/rfc.md` with `find kanban -type f -path '*/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md'` (exactly one match). Do not re-open the ballot.
- Add table `jobs.schedules` on `PostgresDbContext` in a committed EF migration. A schedule row is not `IAggregateRoot`
- Store a 5-field cron, an IANA time zone id, and a missed-run policy. Occurrence instants are `timestamptz`, computed with `TimeZoneInfo`
- Default missed-run is `once`: one coalesced catch-up, then advance. `skip` is opt-in. Do not enqueue one job per missed tick
- The job's idempotency key is the schedule id plus the occurrence instant
- Take the schedule row `FOR UPDATE` in the same transaction as the occurrence insert. Do not advance `next_run_at` when the insert conflicted and the occurrence was not written
- The worker's delay set keeps 728-001's eligible pending deadline, eligible lease expiry, and 15-minute discovery read, and adds the earliest not-paused schedule `next_run_at` to that set, to the startup and discovery reads, and to the empty-claim replacement. An empty claim replaces the job minima and reads this schedule instant again. Discovery is the next wake only when no earlier job deadline and no earlier schedule deadline remain. Recompute after a schedule advance. Do not query during a delay that ends before the next discovery read. 728-001 does not query `jobs.schedules`. This read runs after the schedule migration
- A test with `jobs.schedules` present shows the worker delays until that schedule instant. 728-001's queue-only startup test already passes without the table
- An empty-claim test loads one supported pending job due now and one unpaused schedule due one minute later. Another replica cancels that job before the claim, so the claim returns no row and both replacement job minima are absent. The worker delays until the schedule instant, does not wait for the 15-minute discovery read, and still enqueues that occurrence when the missed-run policy is `skip`. Drive the delay with `TimeProvider`
- Register no schedule for Microsoft 365 directory sync
No new Aspire resource and no external HTTP kicker. Unattended cron on `aca-neon` is an operator setting min replicas to 1. This task does not change `AcaNeonCompute.MinReplicas`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4

- Fix pass for M1–M4 removed JobStore.NextAsync, added post-commit error logging and regression coverage, corrected the shipped worker and deployment guidance, and documented schedule ordering and locking in the Design regions.
- Round 2: Done
## Notes

- The adopted Decision 4 and the task specify one catch-up by default. The earlier draft's default was superseded.
- The migration guard precedes the combined read. Only the two job minima apply the future-only filter after an empty claim.
- Five numeric fields accept lists, steps and ranges. Sunday is 0 or 7. Nonexistent local times are skipped and ambiguous times use the BCL standard-time conversion.
- The worker treats the first minute from the deadline as the on-time window for skip. This accommodates database and timer latency at cron's minute resolution. A later wake advances without enqueueing.
- Invalid schedules and insert conflicts pause the affected row with its original deadline intact. This prevents an overdue row from monopolizing the worker. Repair and resume the row to retry.
- The timer tests use TimeProvider and move PostgreSQL eligibility separately, as the queue tests do. The command interceptor cancels the pending job through a second connection before the claim executes.
- EF scaffolding required restoring the infrastructure and startup projects in this fresh worktree. The build identified analyzer issues and the test file length limit. The schedule tests now share the worker fixture through a partial test class.

## Results

The existing worker now wakes for recurring schedules alongside pending jobs, expiring leases and discovery. The EF migration adds indexed, pausable schedules with five-field cron and IANA time zones. Each due row is locked while the worker inserts an occurrence and advances its deadline in one transaction. Downtime produces one catch-up by default. An empty job claim preserves the next scheduled wake. Invalid schedules and occurrence conflicts pause without moving the deadline. After commit, the worker logs the schedule id and reason. Microsoft 365 directory sync stays manual and replica settings are unchanged.

### How to validate

- Smoke with `./bin/dev build`. Passed with zero warnings and zero errors.
- Run `./bin/dev test tests/container-apps/web/web-infrastructure-tests/job-queue-tests.cs tests/container-apps/web/web-infrastructure-tests/job-schedule-tests.cs`. Both are project files without standalone JARIBU_MULTI guards. The CLI selected the shared Durable_jobs class once. All 17 tests passed against Postgres with zero skips.
- `job-queue-tests.cs` passed. Expect supported retries and lease discovery to keep their deadlines.
- `job-schedule-tests.cs` passed. Expect startup and an empty claim to wake at the one-minute schedule without intermediate queries. Expect a skip occurrence at that wake, one catch-up after downtime, no advance on conflict and local-time conversion across both DST transitions.
- `ganda repo audit --fix` passed 49 checks with zero failures. Five warnings covered build settings, gitignore scope, TimeWarp.Mail release resolution, workflow settings and unmatched written paths.

#### Round 1 fixes

- Smoke with `./bin/dev build`. Passed with zero warnings and errors after correcting the TWA0023 test variable name.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/job-schedule-tests.cs` passed all 18 Durable_jobs tests with zero skips. This project file has no standalone JARIBU_MULTI guard. Expect invalid cron to pause the row, retain its deadline, enqueue nothing and log one error with the schedule id and reason. Expect an occurrence conflict to retain the deadline and log the conflicting key.
- `./bin/dev lint-skills` passed all 19 skills and both evaluation files.
- `ganda repo audit --fix` passed 48 checks with zero failures and six warnings.

### Review

- Round 1 (general, effort 3, claude-opus-5-6) at 2c2a6c0c1: 3 suggestions and 1 nit, all open. No bugs. Disposition pending a fix pass. The goal restatement matches the task, so no misread is recorded. Findings are in `review/round-1/`, with the framework in `review/review-framework.md`.
- Round 2 (general, effort 2, claude-opus-5-6) at c7731ce02: reviewed the fix delta. M1, M2, M3 and M4 are fixed, and there are no new findings. Final counts: 3 suggestions and 1 nit fixed, 0 open, 0 wontfix. Disposition: clean. The last merged review is in `review/round-2/`.
