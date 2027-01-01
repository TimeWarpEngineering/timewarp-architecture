# Add the Postgres job queue and worker

Lands-with: 728

## Description

Add the Postgres job table and the web-server worker that claims and runs those jobs. The binding rules are `skills/tw-background-jobs`. The debate is task 728, Decisions 1, 3, and 4. Locate `rfc/rfc.md` with `find kanban -type f -path '*/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md'` (exactly one match). Do not re-open them.

No new NuGet package, no broker, no new Aspire resource, and no new template symbol. Do not change `AcaNeonCompute.MinReplicas` or `MaxReplicas`. Do not add a directory-sync schedule. Recurring schedules are 728-002. The named lock port is 728-003. The admin page and the two permission ids are 728-004.

## Checklist

- [ ] Add schema `jobs`, table `jobs`, on `PostgresDbContext`, as a committed EF migration. The row is not `IAggregateRoot`
- [ ] Enqueue with `INSERT … ON CONFLICT DO NOTHING` on the caller's open transaction. Do not call `SaveChanges` from enqueue and do not stage a tracked entity. Without an open transaction, or without a connection string, throw `InvalidOperationException`
- [ ] Partial unique index on `idempotency_key` where it is not null. Partial unique index on `singleton_key` where it is not null and status is `pending` or `leased`
- [ ] Test that a duplicate enqueue leaves the surrounding domain write committed, and that a `dead` singleton row does not block a new enqueue of that key
- [ ] Store a `TimeWarp.Mediator` worker request (closed type name, payload version, JSON). Do not dispatch an HTTP command. `IIdempotentCommand` is not this table's key
- [ ] Claim in one short transaction, then run the handler outside that transaction and outside the execution-strategy retry. Generate the claim token before the statement. Before a retried claim, select that token and do not lease a second row when it already exists
- [ ] Claim with `FOR UPDATE SKIP LOCKED`, `type_name = ANY($known)`, lease 60 seconds, and increment `attempt` when reclaiming an expired lease. Unknown types stay `pending`
- [ ] Heartbeat, success, failure, and cancel require `id`, `worker_id`, `claim_token`, and `status = 'leased'`. Returning a row to `pending` clears `lease_until`, `worker_id`, and `claim_token`. Delays are SQL `now() + …`
- [ ] A throw increments `attempt` in the failure update. A shutdown cancel does not. After 8 attempts the status is `dead`. Full jitter is `min(15 minutes, 2 seconds * 2^attempt)`. There is no second dead-letter table
- [ ] Heartbeat every 20 seconds with a command timeout of about 5 seconds and one try. If it times out, cancel the handler
- [ ] Host a `BackgroundService` in web-server under `#if postgres`. Wake on an in-process signal after a local commit, one startup drain, and `Task.Delay` until a deadline this process already knows. No query while waiting. No `LISTEN`/`NOTIFY`, no empty-queue poll, no Postgres check on `/alive`
- [ ] Wait on `IPendingMigrationsProbe` and do not query the job tables while a migration is pending
- [ ] While already awake, delete `succeeded` and `cancelled` rows older than 14 days, `LIMIT 100`. Keep `dead` until retry, cancel, or 30 days. No retention timer
- [ ] Register counters `jobs.claimed`, `jobs.succeeded`, `jobs.dead`, and `jobs.lease_expired`, plus an execute span. The meter name lives in `TimeWarp.Foundation.Configuration` and is registered in service-defaults. No gauge that selects the queue
- [ ] One job at a time. A file payload is a storage key, not the bytes

## Notes

Statuses are `pending`, `leased`, `succeeded`, `dead`, and `cancelled`. A file job uses the existing blob-key shape (`IFeedbackAttachmentBlobStore`), not a new `IBlobStore`. When task 726 builds `IEmailOutbox`, that port enqueues through this table. This task does not build the outbox.
