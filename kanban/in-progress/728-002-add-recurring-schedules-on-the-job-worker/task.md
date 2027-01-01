# Add recurring schedules on the job worker

Lands-with: 728

## Description

Add recurring schedules on the worker from 728-001. The binding rules are `skills/tw-background-jobs`, Decision 4. Locate `rfc/rfc.md` with `find kanban -type f -path '*/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md'` (exactly one match). Do not re-open the ballot.

## Depends on

- 728-001

## Checklist

- [x] Add table `jobs.schedules` on `PostgresDbContext` in a committed EF migration. A schedule row is not `IAggregateRoot`
- [x] Store a 5-field cron, an IANA time zone id, and a missed-run policy. Occurrence instants are `timestamptz`, computed with `TimeZoneInfo`
- [x] Default missed-run is `once`: one coalesced catch-up, then advance. `skip` is opt-in. Do not enqueue one job per missed tick
- [x] The job's idempotency key is the schedule id plus the occurrence instant
- [x] Take the schedule row `FOR UPDATE` in the same transaction as the occurrence insert. Do not advance `next_run_at` when the insert conflicted and the occurrence was not written
- [x] The worker's delay set keeps 728-001's eligible pending deadline, eligible lease expiry, and 15-minute discovery read, and adds the earliest not-paused schedule `next_run_at` to that set, to the startup and discovery reads, and to the empty-claim replacement. An empty claim replaces the job minima and reads this schedule instant again. Discovery is the next wake only when no earlier job deadline and no earlier schedule deadline remain. Recompute after a schedule advance. Do not query during a delay that ends before the next discovery read. 728-001 does not query `jobs.schedules`. This read runs after the schedule migration
- [x] A test with `jobs.schedules` present shows the worker delays until that schedule instant. 728-001's queue-only startup test already passes without the table
- [x] An empty-claim test loads one supported pending job due now and one unpaused schedule due one minute later. Another replica cancels that job before the claim, so the claim returns no row and both replacement job minima are absent. The worker delays until the schedule instant, does not wait for the 15-minute discovery read, and still enqueues that occurrence when the missed-run policy is `skip`. Drive the delay with `TimeProvider`
- [x] Register no schedule for Microsoft 365 directory sync

## Notes

No new Aspire resource and no external HTTP kicker. Unattended cron on `aca-neon` is an operator setting min replicas to 1. This task does not change `AcaNeonCompute.MinReplicas`.
