# Add recurring schedules on the job worker

Lands-with: 728

## Description

Add recurring schedules on the worker from 728-001. The binding rules are `skills/tw-background-jobs`, Decision 4. Locate `rfc/rfc.md` with `find kanban -type f -path '*/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md'` (exactly one match). Do not re-open the ballot.

## Depends on

- 728-001

## Checklist

- [ ] Add table `jobs.schedules` on `PostgresDbContext` in a committed EF migration. A schedule row is not `IAggregateRoot`
- [ ] Store a 5-field cron, an IANA time zone id, and a missed-run policy. Occurrence instants are `timestamptz`, computed with `TimeZoneInfo`
- [ ] Default missed-run is `once`: one coalesced catch-up, then advance. `skip` is opt-in. Do not enqueue one job per missed tick
- [ ] The job's idempotency key is the schedule id plus the occurrence instant
- [ ] Take the schedule row `FOR UPDATE` in the same transaction as the occurrence insert. Do not advance `next_run_at` when the insert conflicted and the occurrence was not written
- [ ] The worker's delay set keeps 728-001's eligible pending deadline, eligible lease expiry, and 15-minute discovery read, and adds the earliest not-paused schedule `next_run_at` to that set and to the startup and discovery reads. Recompute after a schedule advance. Do not query during a delay that ends before the next discovery read. 728-001 does not query `jobs.schedules`. This read runs after the schedule migration
- [ ] A test with `jobs.schedules` present shows the worker delays until that schedule instant. 728-001's queue-only startup test already passes without the table
- [ ] Register no schedule for Microsoft 365 directory sync

## Notes

No new Aspire resource and no external HTTP kicker. Unattended cron on `aca-neon` is an operator setting min replicas to 1. This task does not change `AcaNeonCompute.MinReplicas`.
