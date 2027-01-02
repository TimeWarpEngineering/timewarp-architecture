---
name: tw-background-jobs
description: "**TIMEWARP SKILL** — Postgres-backed durable jobs, recurring schedules, and named locks on the one PostgresDbContext. No broker, no session advisory lock, no five-minute empty poll. Invoke before adding a background worker, a cron schedule, an outbox consumer, or a cross-replica lock. WHEN: background job, job queue, FOR UPDATE SKIP LOCKED, recurring schedule, cron, distributed lock, advisory lock, pg_try_advisory_xact_lock, dead letter, worker lease."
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
7. Do not poll Postgres to see whether work is due, and do not query on an interval of 5 minutes or less. Neon suspends 5 minutes after the last query, so that interval never lets it suspend, and 0.25 CU left running spends the 100 CU-hour Free grant. While this process is running, one discovery read every 15 minutes loads a retry or a lease another replica committed after the previous read, including when the eligible set is empty. That gap leaves a suspend window. A deadline this process has already loaded, when it is sooner than the next discovery read, wakes with no query in between. `/alive` stays free of database checks. Do not add a gauge that `SELECT`s the queue, including on `/api/health`.

## Queue

Schema `jobs`, table `jobs`, on the one `PostgresDbContext`. The row is not `IAggregateRoot`. The claim write is one `UPDATE`, and `AggregateDbContext` would bump `Version` on an aggregate.

The stored type is a `TimeWarp.Mediator` worker request: closed type name, payload version, and the JSON of that request. It is not an HTTP command. A handler that reads `ICurrentPrincipalAccessor` has no session here. `IIdempotentCommand` is the HTTP version-conflict marker. It is not this table's key.

Enqueue is `INSERT … ON CONFLICT DO NOTHING` on the open transaction. A tracked `Add` does not emit that clause, and a unique violation aborts the domain write. Without an open transaction, or without a connection string, enqueue throws `InvalidOperationException`. Tests register a fake.

Statuses: `pending`, `leased`, `succeeded`, `dead`, `cancelled`. `cancel_requested` is a boolean column, not a status. It stays false unless an operator has asked the worker that holds a lease to stop. Partial unique index on `idempotency_key` where it is not null. Partial unique index on `singleton_key` where it is not null and status is `pending` or `leased`. A `dead` row does not block the next enqueue of that singleton. A duplicate insert does not roll back the caller's domain write. Prove both with tests.

Claim one short transaction, then run the handler outside that transaction and outside the execution-strategy retry. The claim write goes through `PostgresSave.ExecuteAsync`, or the same checks that method uses: capture `pg_current_xact_id()` after the statement returns, and on retry read `pg_xact_status` of that id before running the statement again. Replay only when the status is `aborted`. `committed` means do not run the claim again. `in progress` waits inside the execution strategy's bounded retries and does not replay. Any other status, including null, fails closed and does not replay. Generate the claim token (a uuid) before the statement and keep it for this attempt.

A missing row for that token is not an abort. The commit may still be running, or another worker may have reclaimed the row and stored a new token. Do not lease a different row on that evidence. After `committed`, load the row by the token this attempt stored. Dispatch only when that row is still this worker's: `claim_token` matches, `worker_id` matches, `status` is `leased`, and `lease_until` is still ahead of Postgres `now()`. If any check fails, do not dispatch and do not claim another row in this retry. Prove it with a lost-commit-reply test in the shape of `tests/container-apps/web/web-infrastructure-tests/postgres-save-retry-tests.cs`: the first commit reply is lost, exactly one row ends leased for that token, and a token another worker has replaced does not dispatch or lease a second job.

Support is the list of `(type_name, payload_version)` pairs this build can run. The same type name with a payload version that is not in the list is unsupported, including a newer version an older revision still recognizes by name. There is no implicit "any version of a known type" rule. A worker may list several versions of one type when it has a reader for each. The claim filter is that pair list. A pair this worker does not list stays `pending`. The worker does not lease it, does not increment `attempt`, and does not mark it `dead`, so a revision that lists the pair can claim it. Two Azure Container Apps revisions can overlap: replica limits are per revision. Prove it with a mixed-version test: one type name, two payload versions; the older worker leases only its pair and leaves the newer row `pending`; a worker that lists the newer pair then leases that row.

```sql
WITH next_job AS (
  SELECT id, attempt, cancel_requested,
         (lease_until IS NOT NULL AND lease_until < now()) AS reclaim
  FROM jobs.jobs
  WHERE (type_name, payload_version) = ANY($supported)
    AND status IN ('pending', 'leased')
    AND next_run_at <= now()
    AND (lease_until IS NULL OR lease_until < now())
  ORDER BY next_run_at
  FOR UPDATE SKIP LOCKED
  LIMIT 1
),
updated AS (
  UPDATE jobs.jobs AS job
  SET status = CASE
        WHEN next_job.cancel_requested THEN 'cancelled'
        WHEN next_job.attempt >= 8 OR (next_job.reclaim AND next_job.attempt + 1 >= 8) THEN 'dead'
        ELSE 'leased'
      END,
      attempt = CASE
        WHEN next_job.cancel_requested THEN next_job.attempt
        WHEN next_job.reclaim THEN next_job.attempt + 1
        ELSE next_job.attempt
      END,
      lease_until = CASE
        WHEN next_job.cancel_requested
          OR next_job.attempt >= 8
          OR (next_job.reclaim AND next_job.attempt + 1 >= 8) THEN NULL
        ELSE now() + interval '60 seconds'
      END,
      worker_id = CASE
        WHEN next_job.cancel_requested
          OR next_job.attempt >= 8
          OR (next_job.reclaim AND next_job.attempt + 1 >= 8) THEN NULL
        ELSE $worker
      END,
      claim_token = CASE
        WHEN next_job.cancel_requested
          OR next_job.attempt >= 8
          OR (next_job.reclaim AND next_job.attempt + 1 >= 8) THEN NULL
        ELSE $token
      END,
      cancel_requested = CASE
        WHEN next_job.cancel_requested
          OR next_job.attempt >= 8
          OR (next_job.reclaim AND next_job.attempt + 1 >= 8) THEN false
        ELSE job.cancel_requested
      END
  FROM next_job
  WHERE job.id = next_job.id
  RETURNING job.*
)
SELECT * FROM updated WHERE status = 'leased';
```

`$supported` is the pair list above. The outer `SELECT` is the dispatch result. A row the update sets to `dead` or `cancelled` is not returned, so it is not dispatched. That transition still commits: ownership (`lease_until`, `worker_id`, `claim_token`) is cleared in the same update.

A reclaim of an expired lease increments `attempt` in that update. When the increment would reach 8, or the row is already at 8, the same update sets `dead`, clears ownership, and excludes the row from dispatch. Repeated crashes stop at the ceiling. A throw increments `attempt` in the failure update and sets `dead` when the new value is 8 or more. Otherwise the failure update sets `pending`, sets `next_run_at` to `now()` plus full jitter `min(15 minutes, 2 seconds * 2^attempt)`, and clears ownership. A throw while `cancel_requested` is set, including cancellation of the handler token, completes `cancelled`, does not increment `attempt`, and does not follow that retry path. A shutdown that is not an operator cancel sets `pending`, sets `next_run_at` to `now()`, does not increment `attempt`, and clears ownership. There is no second dead-letter table. Prove the ceiling with a crash-only test: expired leases and no failure update, the reclaim that reaches 8 leaves the row `dead`, and the handler is not invoked for that reclaim.

Worker-owned heartbeat, success, failure, and shutdown all require `id`, `worker_id`, `claim_token`, and `status = 'leased'`. `worker_id` alone lets a stale handler complete a row someone else reacquired. Returning a row to `pending` clears `lease_until`, `worker_id`, `claim_token`, and `cancel_requested`. Delays are SQL `now() + …`. Due and lease checks use Postgres `now()`.

Operator cancellation is not that predicate. A pending row has no worker credentials. Pending cancel is one conditional update: `WHERE id = $id AND status = 'pending'`, set `cancelled`, set `cancel_requested` false, and clear ownership. It does not require a claim token. Zero rows means the job left `pending`. Do not apply this statement to a leased row.

Leased cancel is a request, not a terminal write. `UPDATE … SET cancel_requested = true WHERE id = $id AND status = 'leased'`. It does not change `status`, `lease_until`, `worker_id`, or `claim_token`, and it does not require the worker's token. Zero rows means the row is no longer leased. Do not overwrite `succeeded`, `dead`, or `cancelled`.

The heartbeat is the cooperative signal. It extends `lease_until` under the worker-owned predicate and returns `cancel_requested`. When that value is true, cancel the handler's `CancellationToken`. The heartbeat does not itself set `cancelled`. When the token fires because of the request, the worker completes `cancelled` under the same leased predicate and clears ownership and `cancel_requested`. A shutdown that finds `cancel_requested` completes `cancelled` the same way, instead of returning the row to `pending`. If the owning worker never completes the request, the next claim sees `cancel_requested`, sets `cancelled`, clears ownership, does not increment `attempt`, and does not dispatch.

Completion races use that same leased predicate for success, failure, shutdown, and cancel completion. The first commit wins. A later update matches zero rows and must not change the row. A success that commits first stays `succeeded`. The operator request does not flip it. A cancel completion that commits first stays `cancelled`, and a late success must not set `succeeded`. Pending cancel and claim are both conditional: if cancel commits first, the claim filter no longer matches; if the claim commits first, the pending update matches zero rows and the operator uses the leased request. Prove pending cancel, and prove cancel racing success, with tests.

Lease 60 seconds. Heartbeat every 20 seconds on its own short command, about 5 seconds, one try. The pooled string's `Timeout=30` and the aca-neon retry count of 6 can outlast the lease. If the heartbeat times out, cancel the handler.

The worker waits on `IPendingMigrationsProbe` and does not touch the job tables while a migration is pending. `dev deploy` migrates after it deploys.

While the worker is already awake, delete `succeeded` and `cancelled` rows older than 14 days, `LIMIT 100`. Keep `dead` until retry, cancel, or 30 days. No retention timer.

A file job stores a blob storage key, not the bytes. One job at a time: aca-neon is 0.25 CPU and 0.5Gi. `IEmailOutbox` (task 726) enqueues through this table when that port is built. It does not start a second poller.

Counters only, recorded when the worker acts: `jobs.claimed`, `jobs.succeeded`, `jobs.dead`, `jobs.lease_expired`, and a span around execute. Register the meter in service-defaults the way `AnalyticsMeters` is registered. Put the name in `TimeWarp.Foundation.Configuration`. Service-defaults cannot reference web.

## Schedules

Table `jobs.schedules`. Five-field cron, an IANA time zone, occurrence instants as `timestamptz` via `TimeZoneInfo`. The default missed-run policy is **once**: if `now()` is past `next_run_at`, enqueue one catch-up, then advance. **Skip** is opt-in. Enqueue during the first minute starting at the deadline to allow for timer and database latency. At one minute late or more, advance without enqueueing.

If the cron or time zone is invalid or the occurrence insert conflicts, pause the row and keep its original deadline. After commit the worker logs the schedule id and reason at Error. Repair the row or resolve the conflict before resuming it.

Take the schedule row `FOR UPDATE` in the same transaction as the occurrence insert. `ON CONFLICT DO NOTHING` plus an unconditional `next_run_at` update drops an occurrence. The job's idempotency key is the schedule id plus the occurrence instant. No leader election. No directory-sync schedule.

why: task 728-002 review M3 (2027-01-02)

## Worker

A `BackgroundService` in web-server. No new Aspire resource. Do not change `AcaNeonCompute.MinReplicas` (0) or `MaxReplicas` (1).

Wake with an in-process signal after a local commit, one startup read, a discovery read, and `Task.Delay` until the earliest instant in this process's set. Wait for the migration probe to report no pending migrations before reading deadlines. At startup and discovery, one query reads the earliest eligible pending `next_run_at`, eligible `lease_until` and unpaused `jobs.schedules.next_run_at`. Include the next discovery instant in the delay set. Advance due schedules before claiming jobs. Recompute deadlines after each schedule advance and every job state change this process commits. Do not query during a delay that ends before the next discovery read. No `LISTEN`/`NOTIFY`. No one-second poll. No five-minute empty poll.

Eligible rows are this worker's supported `(type_name, payload_version)` pairs, the same list the claim uses. An unsupported pending or leased row is not a minimum. An overdue unsupported row must not pin the earliest instant in the past, and it must not hide a later supported retry.

The discovery instant is 15 minutes after the last startup read, discovery read, unsuccessful-claim replacement, or local commit. A local commit moves it forward to 15 minutes after that commit, so a retry this process just wrote is not interrupted by a read. It stays in the set when the job minima are empty. A replica that started before another replica committed a retry or a lease loads that row on this read after the writer exits, with no restart and no later enqueue. The read refreshes both job minima and the schedule deadline. It is not a due-check of deadlines this process already holds. When a loaded job deadline or a not-paused schedule instant is sooner than the next discovery read, delay until that earlier instant and do not query in between. When every loaded job deadline and every loaded schedule instant is later, or none remains, run the discovery read first, replace those minima, and delay again. A process that is not running does not read. Scaled to zero, nothing runs until a process starts. The template default stays min replicas 0.

A claim that returns no row drops the job instant that just fired and replaces the job minima from a fresh eligible-minima read. The replacement pending minimum is the earliest supported `next_run_at` strictly after Postgres `now()`. The replacement lease minimum is the earliest supported `lease_until` strictly after Postgres `now()`. The same query reads the earliest unpaused schedule deadline even if it is already due. A schedule this process already loaded is not discarded because the job claim returned nothing. The next wake is the earliest instant still in the set. Choose the discovery instant only when no earlier job deadline and no earlier schedule deadline remain. Do not claim again until that wake or a local signal. A past job instant that produced no row is not kept and is not polled in a loop.

A failed job returns to `pending` with a future `next_run_at` and a cleared lease. That `next_run_at` enters the set. When it falls inside the discovery gap, this process wakes for the retry with no later enqueue, no schedule, and no query during that delay. Prove it with a test: one failed job whose `next_run_at` is inside the gap, no second enqueue, no job-table query while that delay is outstanding, and the handler runs again at that `next_run_at`. Drive the delay with `TimeProvider`.

Prove discovery with a two-replica test. The survivor finishes its startup read. The writer then commits a retry `next_run_at` or a lease and exits. The survivor is that same process: no restart and no enqueue. It loads the row on the discovery read and runs or reclaims it. Drive the delay with `TimeProvider`. Do not wait out the production gap.

Prove the eligible minimum with a test that inserts an overdue unsupported pending job and a later supported retry. The delay is the supported `next_run_at`. The worker does not spin on the overdue row. The unsupported row stays `pending`. The supported handler runs at its instant.

With the schedule migration applied, prove the startup read delays until the earliest unpaused schedule even when the queue is empty.

Prove an empty claim keeps a nearer schedule. The worker has loaded one supported pending job due now and one unpaused schedule due one minute later. Another replica cancels that job before this claim, so the claim returns no row and both replacement job minima are absent. The delay is that schedule instant. The worker does not wait for the discovery read, and the occurrence is still enqueued when the missed-run policy is skip. Drive the delay with `TimeProvider`.

Azure Container Apps scale follows HTTP. `cooldownPeriod` defaults to 300 seconds (https://learn.microsoft.com/en-us/azure/container-apps/scale-app). A running job does not keep the replica. The lease, the supported-pair filter, and the discovery read cover a new process and a revision overlap, including a commit the writer makes after the survivor's startup read and before the writer exits. Unattended cron means the operator sets min replicas to 1. The template default stays 0. The `aca` target already publishes min replicas 1 onto Flexible Server and uses this same loop. There is no external HTTP kicker in v1. Neon documents that a query every 15 minutes still suspends and a query every 5 minutes does not (https://neon.com/guides/why-cron-job-keeps-neon-awake, checked 2027-01-01).

## Locks

`IAdvisoryLock.TryEnter` runs `pg_try_advisory_xact_lock` on the caller's open transaction and returns false when the key is held. It throws when there is no transaction. It does not wait.

The directory-sync key is the constant `7831286459201`. Do not change that integer. A rolling deploy still has a replica locking the literal, and one commit cannot move every replica at once.

Any other name is SHA-256 of the UTF-8 name, first 8 bytes, big-endian `Int64`. A unit test lists every name the template uses and fails when two names share a key. Do not use `hashtext`.

A session advisory lock on the pooled connection is forbidden. Neon transaction pooling does not support it (https://neon.com/docs/connect/connection-pooling). A transaction-scoped advisory lock ends when the transaction ends, which is when the pooler returns the connection.

Work that commits, calls the network, and commits again uses a lease row (the job lease above), not an advisory lock held across the call.

`DirectoryMemory.SemaphoreSlim` stays the directory exclusion when `PostgresDbContext` is not registered, and it still waits. The Postgres directory path still fails fast with `DirectoryBusyException`. Do not make those two paths match unless the directory tests allow it. Task 676 stays manual.

## Admin

Page `/admin/jobs`, `#if postgres`. Policies `admin.jobs.read` and `admin.jobs.manage`. Both are `admin.*`, so they are protected core and Administrator-seeded, with a `role_permissions` migration. `admin.access` is the nav audience lock. It is not the page policy. Do not add a single `admin.jobs` id.

List by status, show the next run, retry a `dead` row (`pending`, attempt 0, `next_run_at` now, `cancel_requested` false), pause or resume a schedule. Cancel is the two operator statements in the queue section: pending cancel terminates a `pending` row, and leased cancel only sets `cancel_requested`. No JSON edit, no arbitrary SQL, no history delete.

## Related

- `skills/tw-deploy/references/azure-container-apps-neon.md` — pooler knobs and scale-to-zero
- `tw-aggregate-pattern` — job rows are not aggregates
- `tw-audit-trail` — this table is not the business audit trail. Retention deletes it. A handler that commits a business change writes that trail from the caller copied onto the payload at enqueue. Scheduled dispatch writes `jobs.schedules.id` into that payload; the new job id is not the audit causation.

why: task 749 review round 1 M5 (2027-01-02)
- `PostgresDbContext` Design — the directory advisory lock
- `AcaNeonCompute` Design — no poll of 5 minutes or less; the discovery read is 15 minutes

why: task 728 (2027-01-01).
