---
name: tw-background-jobs
description: "**TIMEWARP SKILL** — Postgres-backed durable jobs, recurring schedules, and named locks on the one PostgresDbContext. No broker, no session advisory lock, no empty-queue poll. Invoke before adding a background worker, a cron schedule, an outbox consumer, or a cross-replica lock. WHEN: background job, job queue, FOR UPDATE SKIP LOCKED, recurring schedule, cron, distributed lock, advisory lock, pg_try_advisory_xact_lock, dead letter, worker lease."
when_to_use: background job, job queue, durable job, recurring schedule, cron, distributed lock, advisory lock, pg_try_advisory_xact_lock, worker lease, dead letter, SKIP LOCKED, outbox consumer
---

# Background jobs

The template's durable work is rows on `PostgresDbContext` and one worker inside web-server.
The debate record is task 728 (`find kanban -type f -path '*/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md'`).
This skill is the rule. Do not add Redis, RabbitMQ, Kafka, Azure Service Bus, Hangfire, TickerQ, Wolverine, or Quartz.

## Invariants

1. Enqueue writes on the caller's open `PostgresDbContext` transaction and does not call `SaveChanges`. A rollback leaves no job.
2. Runtime SQL uses the pooled connection. No session advisory lock, `LISTEN`/`NOTIFY`, session `SET`, SQL `PREPARE`, or `Keepalive` above 0.
3. `SmokeNoPostgres` still builds. The page, the endpoint, and the hosted service are `#if postgres`. `(!postgres)` does not exclude web-spa or web-server.
4. Microsoft 365 directory sync stays a manual preview and apply. No schedule and no timer.
5. No new template symbol. `postgres` is the persistence switch.
6. Schema is a committed EF migration. No `EnsureCreated` and no startup `Migrate`.
7. Do not query Postgres on a timer while the queue is empty. `/alive` stays free of database checks. Do not add a gauge that `SELECT`s the queue, including on `/api/health`.

## Queue

Schema `jobs`, table `jobs`, on the one `PostgresDbContext`. The row is not `IAggregateRoot`. The claim is one `UPDATE`, and `AggregateDbContext` would bump `Version` on an aggregate.

The stored type is a `TimeWarp.Mediator` worker request: closed type name, payload version, and the JSON of that request. It is not an HTTP command. A handler that reads `ICurrentPrincipalAccessor` has no session here. `IIdempotentCommand` is the HTTP version-conflict marker. It is not this table's key.

Enqueue is `INSERT … ON CONFLICT DO NOTHING` on the open transaction. A tracked `Add` does not emit that clause, and a unique violation aborts the domain write. Without an open transaction, or without a connection string, enqueue throws `InvalidOperationException`. Tests register a fake.

Statuses: `pending`, `leased`, `succeeded`, `dead`, `cancelled`. Partial unique index on `idempotency_key` where it is not null. Partial unique index on `singleton_key` where it is not null and status is `pending` or `leased`. A `dead` row does not block the next enqueue of that singleton. A duplicate insert does not roll back the caller's domain write. Prove both with tests.

Claim one short transaction, then run the handler outside that transaction and outside the execution-strategy retry. `CreateExecutionStrategy` replays a delegate after a commit whose reply was lost. Generate the claim token (a uuid) before the statement. Before a retried claim, select that token. If the row exists, the previous attempt committed: do not lease a second row.

```sql
WITH next_job AS (
  SELECT id FROM jobs.jobs
  WHERE type_name = ANY($known)
    AND status IN ('pending', 'leased')
    AND next_run_at <= now()
    AND (lease_until IS NULL OR lease_until < now())
  ORDER BY next_run_at
  FOR UPDATE SKIP LOCKED
  LIMIT 1
)
UPDATE jobs.jobs
SET status = 'leased',
    attempt = CASE WHEN lease_until IS NOT NULL AND lease_until < now() THEN attempt + 1 ELSE attempt END,
    lease_until = now() + interval '60 seconds',
    worker_id = $worker,
    claim_token = $token
FROM next_job
WHERE jobs.jobs.id = next_job.id
RETURNING jobs.jobs.*;
```

`type_name = ANY($known)` so an old revision leaves a new type `pending`. It does not mark it `dead`. Two Azure Container Apps revisions can overlap: replica limits are per revision.

Heartbeat, success, failure, and cancel all require `id`, `worker_id`, `claim_token`, and `status = 'leased'`. `worker_id` alone lets a stale handler complete a row someone else reacquired. Returning a row to `pending` clears `lease_until`, `worker_id`, and `claim_token`. Delays are SQL `now() + …`. Due and lease checks use Postgres `now()`.

A reclaim of an expired lease increments `attempt` in the claim update (the `CASE` above). A throw increments `attempt` in the failure update. A shutdown cancel does not. After 8 attempts the status is `dead`. There is no second dead-letter table. Full jitter is `min(15 minutes, 2 seconds * 2^attempt)`.

Lease 60 seconds. Heartbeat every 20 seconds on its own short command, about 5 seconds, one try. The pooled string's `Timeout=30` and the aca-neon retry count of 6 can outlast the lease. If the heartbeat times out, cancel the handler.

The worker waits on `IPendingMigrationsProbe` and does not touch the job tables while a migration is pending. `dev deploy` migrates after it deploys.

While the worker is already awake, delete `succeeded` and `cancelled` rows older than 14 days, `LIMIT 100`. Keep `dead` until retry, cancel, or 30 days. No retention timer.

A file job stores a blob storage key, not the bytes. One job at a time: aca-neon is 0.25 CPU and 0.5Gi. `IEmailOutbox` (task 726) enqueues through this table when that port is built. It does not start a second poller.

Counters only, recorded when the worker acts: `jobs.claimed`, `jobs.succeeded`, `jobs.dead`, `jobs.lease_expired`, and a span around execute. Register the meter in service-defaults the way `AnalyticsMeters` is registered. Put the name in `TimeWarp.Foundation.Configuration`. Service-defaults cannot reference web.

## Schedules

Table `jobs.schedules`. Five-field cron, an IANA time zone, occurrence instants as `timestamptz` via `TimeZoneInfo`. The default missed-run policy is **once**: if `now()` is past `next_run_at`, enqueue one catch-up, then advance. **Skip** is opt-in for a schedule that must not run late. Once does not enqueue a job per missed tick.

Take the schedule row `FOR UPDATE` in the same transaction as the occurrence insert. `ON CONFLICT DO NOTHING` plus an unconditional `next_run_at` update drops an occurrence. The job's idempotency key is the schedule id plus the occurrence instant. No leader election. No directory-sync schedule.

## Worker

A `BackgroundService` in web-server. No new Aspire resource. Do not change `AcaNeonCompute.MinReplicas` (0) or `MaxReplicas` (1).

Wake with an in-process signal after a local commit, one drain at startup, and `Task.Delay` until the earliest deadline this process already knows (schedule instant or lease expiry). Do not query while waiting. No `LISTEN`/`NOTIFY`. No one-second poll. No five-minute empty poll: that query keeps Neon from suspending, and 0.25 CU left running spends the 100 CU-hour Free grant. No safety-sweep query on a timer.

Azure Container Apps scale follows HTTP. `cooldownPeriod` defaults to 300 seconds (https://learn.microsoft.com/en-us/azure/container-apps/scale-app). A running job does not keep the replica. The lease, the startup drain, and the known-type filter cover a scale-in and a revision overlap. Unattended cron means the operator sets min replicas to 1. The template default stays 0. The `aca` target already publishes min replicas 1 onto Flexible Server and uses this same loop. There is no external HTTP kicker in v1.

## Locks

`IAdvisoryLock.TryEnter` runs `pg_try_advisory_xact_lock` on the caller's open transaction and returns false when the key is held. It throws when there is no transaction. It does not wait.

The directory-sync key is the constant `7831286459201`. Do not change that integer. A rolling deploy still has a replica locking the literal, and one commit cannot move every replica at once.

Any other name is SHA-256 of the UTF-8 name, first 8 bytes, big-endian `Int64`. A unit test lists every name the template uses and fails when two names share a key. Do not use `hashtext`.

A session advisory lock on the pooled connection is forbidden. Neon transaction pooling does not support it (https://neon.com/docs/connect/connection-pooling). A transaction-scoped advisory lock ends when the transaction ends, which is when the pooler returns the connection.

Work that commits, calls the network, and commits again uses a lease row (the job lease above), not an advisory lock held across the call.

`DirectoryMemory.SemaphoreSlim` stays the directory exclusion when `PostgresDbContext` is not registered, and it still waits. The Postgres directory path still fails fast with `DirectoryBusyException`. Do not make those two paths match unless the directory tests allow it. Task 676 stays manual.

## Admin

Page `/admin/jobs`, `#if postgres`. Policies `admin.jobs.read` and `admin.jobs.manage`. Both are `admin.*`, so they are protected core and Administrator-seeded, with a `role_permissions` migration. `admin.access` is the nav audience lock. It is not the page policy. Do not add a single `admin.jobs` id.

List by status, show the next run, retry a `dead` row (`pending`, attempt 0, `next_run_at` now), cancel `pending` or `leased`, pause or resume a schedule. No JSON edit, no arbitrary SQL, no history delete.

## Related

- `skills/tw-deploy/references/azure-container-apps-neon.md` — pooler knobs and scale-to-zero
- `tw-aggregate-pattern` — job rows are not aggregates
- `PostgresDbContext` Design — the directory advisory lock
- `AcaNeonCompute` Design — do not poll Postgres from this process

why: task 728 (2027-01-01).
