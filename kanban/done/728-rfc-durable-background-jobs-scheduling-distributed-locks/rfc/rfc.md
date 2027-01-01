# RFC: Durable background jobs, scheduling, and distributed locks

**Status:** decisions resolved 2027-01-01 and folded into `skills/tw-background-jobs`, Design regions, and child kitchens on this task. This file stays the debate record. The resolution section is the outcome. The option text above it is what the reviewers voted on.

**Host:** task 728. Locate this file with `find kanban -type f -path '*/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md'` (exactly one match). The column is not part of the reference.
**Date:** 2027-01-01
**Routine:** `tw-rfc-ballot`

## Why this exists

Generated apps need durable work that outlives one HTTP request, and they need one writer at a time for a named critical section. The examples are a third-party sync, an outbound mail wave, document processing, a digest, and a single leader. The template's deploy path is Neon PostgreSQL plus Azure Container Apps (`tw-deploy`). The baseline must not add Redis, RabbitMQ, Kafka, or Azure Service Bus.

Today there is no queue, no scheduler, and no lock port. One directory-sync method takes a transaction-scoped advisory lock with a bare integer. Two hosted services run once at startup. `Directory.Packages.props` pins no job library.

## Out of scope

- A broker in the baseline (Redis, RabbitMQ, Kafka, Azure Service Bus).
- Multi-region active-active consensus. One PostgreSQL primary is the exclusion domain.
- Turning task 676's manual Microsoft 365 directory sync into a timer.
- Implementing the queue, the scheduler, the lock port, or the admin page in this pass. Those are child tasks after the ballot.

## Evidence matrix

Verified in this worktree on 2027-01-01. Reviewers re-check any row they rely on.

| Claim | Path | What is there |
| --- | --- | --- |
| One transaction-scoped advisory lock, one magic key | `source/container-apps/web/platform/postgres/postgres-db-context-infrastructure.cs` `RunDirectoryAsync` | `SELECT pg_try_advisory_xact_lock(7831286459201)`. Failure throws `DirectoryBusyException`. The lock and the snapshot upsert share `PostgresSave.ExecuteAsync`. |
| Writes go through the execution strategy | `source/container-apps/web/platform/postgres/postgres-save-infrastructure.cs` | `ExecuteAsync` uses `CreateExecutionStrategy`. A caller that already has a transaction runs the body directly. |
| Postgres module registers nothing without a connection string | `source/container-apps/web/platform/postgres/postgres-db-module-server.cs` | Empty `PostgresDbOptions:ConnectionString` and empty Aspire `ConnectionStrings` key: the module returns. No `DbContext`, no store replacements. Schema is AppHost `AddEFMigrations`, not startup `Migrate`. |
| Retry policy | same file, `PostgresRetryPolicy` | Default 4 retries, 2s max delay. `aca-neon` sets `Postgres:RetryCount=6` and `Postgres:RetryDelaySeconds=8` on web-server only. |
| Directory sync is a manual HTTP action | `source/container-apps/web/projects/web-server/directory-sync/directory-endpoints.cs`, `directory-store.cs` | `ExecuteAsync` runs only from the endpoint (`preview` or `apply`). No `PeriodicTimer`. With a `PostgresDbContext` it calls `RunDirectoryAsync`. Without one it takes `DirectoryMemory.SemaphoreSlim` (one process). |
| Startup hosted services are not workers | `source/container-apps/web/features/identity/site-settings-seed-hosted-service-server.cs`, `entra-scheme-registration-log-hosted-service-server.cs`; `source/container-apps/grpc/platform/codegen/protobuf-generation-hosted-service-server.cs` | `IHostedLifecycleService` / `IHostedService`. No dequeue loop. |
| No job package | `Directory.Packages.props` | Pins `TimeWarp.Mediator` 15.0.0-beta.14, `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0, EF Core 11.0.1. No Hangfire, TickerQ, Wolverine, Quartz, or MassTransit. |
| Template symbols | `.template.config/template.json` `symbols` | Bool parameters are `api`, `grpc`, `web`, `yarp`, `postgres`. `templateRepository` is computed, not a parameter. `(!postgres)` excludes `source/container-apps/web/platform/postgres/**`. |
| One web host, no worker project | `source/container-apps/aspire/projects/aspire-app-host/program.cs` | Compute projects are web, api, grpc, and ingress. No worker resource. |
| `aca` stays at min replicas 1 | `skills/tw-deploy/references/azure-container-apps.md` | "Aspire publishes every app with `minReplicas: 1`". Flexible Server does not suspend. |
| `aca-neon` scales to zero | `source/container-apps/aspire/projects/aspire-app-host/aca-neon-compute.cs` | `MinReplicas = 0`, `MaxReplicas = 1`, 0.25 CPU, 0.5Gi. Design: Neon Free suspends after 5 minutes and that cannot be turned off. No HTTP probe. |
| Pooled Neon string is the app connection | `skills/tw-deploy/references/azure-container-apps-neon.md` | Host contains `-pooler`. Knobs: `Timeout=30`, `Max Auto Prepare=0`, `No Reset On Close=true`, `Channel Binding=Disable`. `Keepalive` must not be above 0. Migrations use the direct host. `/api/health` opens Postgres and must not be polled. `/alive` does not. |
| Neon transaction pooler forbids session features | https://neon.com/docs/connect/connection-pooling (fetched 2027-01-01, page updated 2026-12-22) | PgBouncer `pool_mode=transaction`. Not supported on the pooled connection: `SET`/`RESET`, `LISTEN`/`NOTIFY`, SQL `PREPARE`/`DEALLOCATE`, session-level advisory locks. Direct connection is the documented place for `LISTEN`/`NOTIFY` and session advisory locks. The page does not forbid `pg_advisory_xact_lock` or `FOR UPDATE`. |
| OpenTelemetry export is the Aspire pipeline | `source/container-apps/aspire/projects/aspire-service-defaults/service-defaults-extensions.cs` | `AddOpenTelemetry` with ASP.NET Core, HTTP, and runtime metrics. Extra meters are `AnalyticsMeters.MeterName` and `GenAiTelemetry`. Design: this file stays diffable against upstream; a new meter name has to be registered here or it is not exported. The project cannot reference a web feature, so analytics puts the name in `TimeWarp.Foundation.Configuration`. |
| HTTP resilience does not retry POST | same file | `DisableForUnsafeHttpMethods` on the standard resilience handler. |
| Admin authorization is permission policies | `source/container-apps/web/features/authorization/permission-ids-contracts.cs`; `source/container-apps/web/projects/web-spa/features/admin/roles/pages/RolesListPage.razor.cs` | `PermissionIds.AdminAccess` is `admin.access`. Admin pages use `[Page(..., Policy = PermissionIds....)]` and `[Authorize(Policy = ...)]`. There is no jobs permission. |
| Job rows would not be aggregates | `skills/tw-aggregate-pattern/SKILL.md` persistence section; `postgres-db-context-infrastructure.cs` Design | One `PostgresDbContext`. A second context is an earned exception. Payment rows are not `IAggregateRoot`; stores write them with single SQL. "Actors / outbox are earned exceptions, not the default." |
| Mail has no outbox yet | `kanban/in-progress/726-rfc-production-email/work.md` | Task 726 deferred `IEmailOutbox` and announcement waves until this task has a worker. No second queue should appear for mail. |
| Blob bytes are not a job payload | `source/container-apps/web/platform/postgres/postgres-db-module-server.cs` | `IFeedbackAttachmentBlobStore` is Azure Blob when configured, otherwise `feedback.feedback_attachment_bytes`. A job can store a key. It should not store the bytes. |
| `SmokeNoPostgres` drops the postgres tree | `.template.config/template.json` condition `(!postgres)` | Excludes `platform/postgres/**` and the AppHost postgres resource. Directory sync still compiles and uses the semaphore. |

## Objective invariants

These are not balloted. A resolution that breaks one is out of order.

1. **Same transaction as the domain write.** A durable enqueue adds rows to the caller's `PostgresDbContext` and does not open a second connection and does not call `SaveChanges` itself. The caller's commit is the enqueue. A rollback leaves no job.
2. **Pooled Neon stays legal.** Runtime SQL uses the pooled connection. It does not take session advisory locks, `LISTEN`/`NOTIFY`, session `SET`, or SQL `PREPARE`. It does not set `Keepalive` above 0. Transaction-scoped advisory locks and row locks are allowed inside one transaction that ends before the connection returns to the pool.
3. **`SmokeNoPostgres` still builds and tests.** Queue and lock types that need Postgres compile only with the postgres flag, or they no-op when `PostgresDbModule` skips registration. The in-process directory semaphore stays the exclusion for that build.
4. **Task 676 stays manual.** Nothing in this design registers a schedule or a timer for directory sync. Preview and apply remain the only callers.
5. **No new template symbol.** `postgres` remains the only persistence switch. No `jobs` flag.
6. **No broker.** The baseline does not reference Redis, RabbitMQ, Kafka, or Service Bus.
7. **Migrations stay the schema path.** New tables are committed EF migrations under `platform/postgres/migrations/`. The host does not `EnsureCreated` or `Migrate` at startup.
8. **Do not keep Neon awake.** Do not query Postgres on an interval of 5 minutes or less while no eligible deadline is sooner. Neon suspends 5 minutes after the last query, and that interval never lets it suspend. While the process is running, one discovery read every 15 minutes loads a retry or a lease another replica committed after the previous read, including when the eligible set is empty. A loaded deadline that is sooner wakes with no query in between. `/alive` stays free of database checks. A queue-depth gauge that polls the table is the same mistake as polling `/api/health`.

## Decision 1 — First-party queue or an existing library

### What was evaluated

| Option | License and weight | Same `PostgresDbContext` transaction | Neon pooled connection | .NET 11 / trimming |
| --- | --- | --- | --- | --- |
| First-party EF table, `FOR UPDATE SKIP LOCKED`, `TimeWarp.Mediator` dispatch | No new package. We own the bugs. | The row is an entity on the caller's context. | Ordinary SQL inside short transactions. No `LISTEN`. | Source we compile with the app. |
| TickerQ 5.x (`TickerQ.EntityFrameworkCore`, .NET 11 line `11.5.0-rc.1`) | Current docs are marked commercial. `UseLicense("tickerq.tqlicense")`. Community is free under a revenue test; Business starts at €2,500 per organization per year (https://license.tickerq.net/, fetched 2027-01-01). Older MIT/Apache releases are not the .NET 11 line. | `UseApplicationDbContext` plus `StageAsync` can commit jobs with business data. | The EF doc says TickerQ uses serializable transactions and, behind PgBouncer, wants session pooling or a direct connection, at least for migrations (https://tickerq.net/docs/entity-framework, fetched 2027-01-01). Our app connection is the transaction pooler. | Source generators. The same page says `UseModelCustomizer` replaces EF's `IModelCustomizer`. `AggregateDbContext` seals `ConfigureConventions`. The model is 18 tables, including assistant and dashboard tables, even when those features are off. |
| Hangfire plus `Hangfire.PostgreSql` | Hangfire core is LGPL-3.0. The PostgreSQL storage README says LGPLv3 (https://github.com/hangfire-postgres/Hangfire.PostgreSql). Own schema, own connection, dashboard. | A separate storage connection. Enlisting in an arbitrary EF transaction is not the product's model. | The storage lock is a row in a `lock` table (`PostgreSqlDistributedLock`), not an advisory lock. The storage polls. A poll on an empty queue keeps Neon compute awake. `LISTEN` experiments in that repo are not the supported path, and `LISTEN` is illegal on our pooled string. | Reflection. The Quartz comparison (checked December 2026) marks Hangfire native AOT as no. |
| Wolverine plus its PostgreSQL transport | Wolverine 7.4 is MIT in that same comparison. It is a mediator and a message bus. | Wolverine has an EF transactional outbox. It would be a second dispatcher beside `TimeWarp.Mediator` 15.0.0-beta.14. | Its Postgres transport can use `LISTEN`/`NOTIFY` or database polling. `LISTEN` is illegal on the pooled string. A poll has the same Neon cost as Hangfire. | Code generation exists. The template would still take a framework it does not otherwise need. |

Quartz.NET (Apache-2.0) is a scheduler with an ADO job store. It does not give same-context enqueue, and its store polls. It is not a better fit than the four rows above.

### Options

- **A. First-party.** One schema `jobs` on `PostgresDbContext`. Claim with `FOR UPDATE SKIP LOCKED`. Handlers are mediator requests. No new NuGet dependency.
- **B. TickerQ** as the scheduler and the queue, registered on `PostgresDbContext`.
- **C. Hangfire.PostgreSql.**
- **D. Wolverine** as the bus, including its EF outbox.

### Author lean

**A.** TickerQ's license file would ship in every generated app, its customizer fights the sealed conventions, and its own doc tells pooler users to leave transaction mode. Hangfire is a second schema and a poll loop under LGPL. Wolverine replaces or duplicates `TimeWarp.Mediator`. The queue we need is one table, one claim statement, and the mediator we already pin.

The cost is that we own retries, leases, and cron. Those rules are Decision 3 and Decision 4, not a library's defaults.

## Decision 2 — Lock primitive

### What was compared

| Primitive | Holds across | Pooled Neon | Crash | Fits directory sync |
| --- | --- | --- | --- | --- |
| Session `pg_try_advisory_lock` | Until unlock or session end | Neon lists it as unsupported on the pooled connection. A pooled session can hand the lock to the next client. | Released when that backend session ends, which a pooler may not do promptly | The apply already runs inside one transaction. A session lock is the wrong duration. |
| Transaction `pg_try_advisory_xact_lock` | Until commit or rollback | Legal: the lock ends when the transaction ends, which is when PgBouncer returns the server connection. Neon uses this form in its own rate-limit recipe (`pg_advisory_xact_lock(hashtext(...))`). | Released with the transaction. No leftover row. | This is what `RunDirectoryAsync` does today. The critical section is the snapshot write, which is the transaction. |
| Lease row (`locked_until`, `holder`) | Until the timestamp, renewed by a heartbeat | Ordinary `UPDATE`. Legal on the pooler. The heartbeat is its own short transaction. | A dead holder stops renewing. The next waiter takes the row after `locked_until`. | Heavier than an advisory lock for a critical section that already commits. Right for a job that calls the network between transactions. |

`hashtext` returns a 32-bit integer. Two names can collide. A 64-bit key is `hashtextextended(name, 0)` on the server, or a client hash. Sixty-four bits still collide. The real guarantee for a small set of names is a test that lists them and fails on a duplicate key.

The literal `7831286459201` is the directory-sync key. Replacing it in a rolling deploy, while an old replica still locks the literal, lets two applies run. The value stays until one change moves every replica together.

### Options

- **A. Session advisory locks** as `IDistributedLock`, on the pooled connection.
- **B. Transaction advisory locks only.** No lease table. Long work must keep a transaction open.
- **C. Lease rows only.** Directory sync moves off the advisory lock onto a row.
- **D. Hybrid.** Transaction advisory locks for a critical section that already commits with the work. Lease rows for anything that outlives one transaction (job execution, a schedule claim that must survive a handler). Never a session advisory lock on the pooled connection.

### Author lean

**D.**

- `IAdvisoryLock.TryEnterAsync(name)` runs `pg_try_advisory_xact_lock` on the caller's open transaction and returns false when the key is taken. It throws if there is no transaction. The key is a signed 64-bit value from SHA-256 of the UTF-8 name (first 8 bytes, big-endian). A unit test lists every name the template uses and fails if two names share a key.
- Directory sync keeps `7831286459201` until child 728-003 switches the call and the constant in one commit. That child does not add a timer.
- Job execution does not hold an advisory lock. Decision 3's lease columns are the lock.
- `SmokeNoPostgres` and a missing connection string use a process-local `SemaphoreSlim` per name, which is what `DirectoryMemory` does now. The port's Design region says that fallback does not exclude another process.

## Decision 3 — Job contract, idempotency, retry, dead-letter, cancellation

### Options

- **A. Untyped.** A string name and a JSON object. The worker switches on the name.
- **B. The job is a `TimeWarp.Mediator` request.** The row stores the closed type name, a payload version, and the JSON of that request. The worker calls the mediator. Handlers stay ordinary handlers and must tolerate running more than once.
- **C. A separate `IJob` hierarchy** that is not a mediator request.

### Author lean

**B.** The template already dispatches work through `TimeWarp.Mediator`. A second job interface splits every handler. Untyped names fail only at runtime.

Lifecycle, all on schema `jobs`, table `jobs` (and `schedules` in Decision 4):

- **Enqueue.** The caller adds the entity to the current `PostgresDbContext`. Columns include type name, payload version, JSON, `idempotency_key` (nullable), `singleton_key` (nullable), `status`, `attempt`, `next_run_at`, `lease_until`, `worker_id`. Status is `pending`, `leased`, `succeeded`, `dead`, or `cancelled`.
- **Idempotency.** A unique index on `idempotency_key` where it is not null. Insert is `ON CONFLICT DO NOTHING`. PostgreSQL treats nulls as distinct, so rows without a key do not collide.
- **Singleton.** A unique index on `singleton_key` where it is not null and `status` is `pending` or `leased`. A finished row does not block the next enqueue of that key.
- **Claim.** One short transaction, inside the EF execution strategy, then commit, then the handler. The handler does not run inside that transaction and does not run inside the retry loop (a retry would run the handler twice). The claim is:

```sql
WITH next_job AS (
  SELECT id FROM jobs.jobs
  WHERE status IN ('pending', 'leased')
    AND next_run_at <= now()
    AND (lease_until IS NULL OR lease_until < now())
  ORDER BY next_run_at
  FOR UPDATE SKIP LOCKED
  LIMIT 1
)
UPDATE jobs.jobs
SET status = 'leased', lease_until = now() + interval '60 seconds', worker_id = $worker
FROM next_job
WHERE jobs.jobs.id = next_job.id
RETURNING jobs.jobs.*;
```

- **Lease.** Default 60 seconds. A heartbeat every 20 seconds, in its own transaction, extends `lease_until` only when `worker_id` still matches. A replica that scales in or crashes stops heartbeating. Another replica claims the row after `lease_until`.
- **Retry.** A thrown exception increments `attempt`, sets `pending`, and sets `next_run_at` to `now()` plus full jitter over `min(15 minutes, 2 seconds * 2^attempt)`. After 8 attempts the status is `dead`. Dead is the quarantine. There is no second table.
- **Reclaim counts.** A claim of an expired lease increments `attempt` the same way a throw does. A crash loop reaches `dead` instead of retrying forever.
- **Shutdown.** `IHostApplicationLifetime` stopping, and a heartbeat that fails, cancel the handler's `CancellationToken`. A cooperative cancel on shutdown sets the row back to `pending` with `next_run_at = now()` and does not increment `attempt`. A deploy must not burn the budget.
- **Unknown type or payload version.** Status `dead`, reason stored, no retry.
- **Clock.** Due and lease comparisons use Postgres `now()`, not the replica's clock.
- **Not an aggregate.** The claim is one `UPDATE`. An `IAggregateRoot` version bump on that statement fights the claim. The rows follow the payment-ledger precedent: not `IAggregateRoot`, written with SQL, mapped on `PostgresDbContext`.

`IEmailOutbox`, when task 726 builds it, enqueues through this table in the same `SaveChanges`. It does not start its own poller. A job that reads a file stores the blob key, not the bytes.

## Decision 4 — Where the worker runs, and how it sleeps

### Options

- **A. `BackgroundService` inside web-server.** No new Aspire resource.
- **B. A dedicated worker container app.** Its own replica, its own scale.
- **C. An external scheduler** (an ACA job or a Logic App) that calls an HTTP endpoint to enqueue.

### Author lean

**A.**

`aca-neon` already sets max replicas to 1 and min replicas to 0. A second container would be another replica that either scales to zero (and then runs nothing) or stays up (and bills, and can keep Neon awake). `aca` publishes min replicas 1, so the web process is already up. Kubernetes and Compose scale web-server, not a worker we do not have. One loop in web-server covers every target.

The loop:

- If a row is due, claim one, run it, repeat.
- If nothing is due, sleep until the next schedule's `next_run_at`, but not less than 60 seconds and not more than 5 minutes. The 5-minute cap matches Neon Free's suspend window: the last query is the empty check, Neon can suspend, and the next check is one query. The floor stops a tight loop when a schedule is imminent.
- Do not `LISTEN`/`NOTIFY`. Do not poll every second. Do not add a Postgres check to `/alive`.
- This does not change `AcaNeonCompute.MinReplicas`. While that replica is scaled to zero, the loop is gone and nothing runs. Unattended cron on `aca-neon` means the operator sets min replicas to 1 and accepts the consumption charge. The template default stays 0. Flexible Server (`aca`) does not suspend; the same sleep bounds still apply so a quiet app does not chatter.

Schedules (table `jobs.schedules`):

- A 5-field cron, an IANA time zone id, and a missed-run policy. Occurrence instants are `timestamptz`. The next instant is computed with `TimeZoneInfo` in that zone. DST gaps and overlaps use the BCL's conversion for that id.
- Default missed-run policy is **skip**: after a weekend at scale zero, advance to the next future occurrence. Do not enqueue one job per missed tick. A schedule may opt into **once**: if `now()` is past `next_run_at`, enqueue a single catch-up, then advance.
- The insert of the occurrence's job and the advance of `next_run_at` are one transaction. The job's idempotency key is the schedule id plus the occurrence instant. Two replicas cannot insert two runs. No leader election.
- No schedule is registered for directory sync.

## Decision 5 — Admin surface and packaging

### Options

- **A. Baseline `#if postgres` platform code.** Page `/admin/jobs`. Policy `PermissionIds.AdminAccess`. No new permission id and no new template symbol.
- **B. A new `jobs` symbol in `template.json`, off unless the generator passes it.**
- **C. A new permission `admin.jobs`, seeded onto the administrator role, required by the page.**

### Author lean

**A.**

The queue is useless without Postgres, and the postgres flag already removes `platform/postgres/**`. A second symbol creates a matrix cell (`jobs` without `postgres`) that cannot run. `SmokeNoPostgres` never registers the worker.

`AdminAccess` is the existing administrator gate (`admin.access`). Roles, principals, and feedback use finer policies because those pages already exist and the catalog is seeded. A jobs-only permission needs a new id, a seed change, and a migration of role grants before there is a page. That can be a later task. It is not v1.

The page lists recent rows by status, shows the next run of each schedule, and can retry a `dead` row (sets `pending`, `attempt` 0, `next_run_at` now), cancel a `pending` or `leased` row (`cancelled`; a running handler also sees the stopping token when the worker notices), and pause or resume a schedule. It does not edit JSON, run arbitrary SQL, or delete history.

Telemetry, recorded when the worker acts, not on a timer: counters `jobs.claimed`, `jobs.succeeded`, `jobs.dead`, `jobs.lease_expired`, and a span around execute with type name, attempt, and outcome. No observable gauge that `SELECT`s the queue. The meter and activity names go through `service-defaults` the way `AnalyticsMeters` does, with the constant in `TimeWarp.Foundation.Configuration`, because that project cannot reference web.

Without a connection string, enqueue throws `InvalidOperationException` that names the missing store. Tests that need a queue register a fake. Product features that enqueue are already behind postgres.

## Reviewer opinions

Ballots are copied from the sidecars. They are not rewritten. Model and session are the lines above each ballot.

### Grok 4.7 — architecture

Model: Grok 4.7
Session: unknown
Role: architecture

### Grok 4.7 architecture — 2027-01-01
**Overall:** Agree with A / D / B / A / A. The lean fits this tree; the child tasks still have to close enqueue, lease completion, and idle sleep against code that is already here.
**Decision 1 (library):** A — First-party. `Directory.Packages.props` pins `TimeWarp.Mediator` 15.0.0-beta.14, EF Core 11.0.1, and `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0, and it has no Hangfire, TickerQ, Wolverine, Quartz, or MassTransit pin. `AggregateDbContext.ConfigureConventions` is sealed and always registers `AggregateVersionConvention` (`aggregate-db-context.cs`). Invariant 1 needs a row on the caller's `PostgresDbContext`, and the app string is the Neon transaction pooler (`azure-container-apps-neon.md`). A second bus, a second connection, or a poller/`LISTEN` transport fails that pair. Owning retry and cron is the cost of A, not a reason to take B, C, or D.
**Decision 2 (lock):** D — Hybrid. `RunDirectoryAsync` already takes `pg_try_advisory_xact_lock(7831286459201)` inside `PostgresSave.ExecuteAsync`, then upserts `identity.directory_sync` in that same transaction. The Neon guide pins the app host to PgBouncer transaction mode (`-pooler`, `Max Auto Prepare=0`, `No Reset On Close=true`), so a session advisory lock can stick to a backend the pooler gives to the next client. A lease row is the right lock for work that commits, calls the network, and commits again. Lease-only would replace a lock that already matches the directory transaction, and it would change `7831286459201` while an old replica can still hold it. Keep the literal until one commit moves every replica, and keep the process-local `DirectoryMemory.SemaphoreSlim` when `PostgresDbContext` was not registered.
**Decision 3 (contract):** B — The job is a mediator request, not an untyped name and not a second `IJob` hierarchy. The worker must not replay today's HTTP commands. Those handlers take the actor from `ICurrentPrincipalAccessor` (for example `submit-feedback-handler-application.cs`), and a hosted loop has no session. The stored type is a worker request whose actor and arguments are in the JSON. `IIdempotentCommand` is only the existing version-conflict marker. It is not this table's idempotency key.
**Decision 4 (topology):** A — `program.cs` has web, api, grpc, and ingress, and no worker resource. `AcaNeonCompute` is `MinReplicas = 0`, `MaxReplicas = 1`, 0.25 CPU, 0.5Gi. A second app either scales to zero with the site or stays up and bills. The `aca` guide still publishes `minReplicas: 1` onto Flexible Server, which does not suspend, so the same loop covers that target. An external HTTP kicker would enqueue outside the caller's transaction.
**Decision 5 (admin):** A — Bool template parameters are only `api`, `grpc`, `web`, `yarp`, and `postgres`. `templateRepository` is computed. A `jobs` symbol adds a matrix cell that cannot run without Postgres. `PermissionIds` has `admin.access` and no jobs id. `AdminPermissions` already grants `AdminAccess` only to Administrator. Roles, principals, and feedback use finer policies because those pages exist. A manage-shaped id can wait until the page is real. Do not add one in v1.
**Anything the author missed:** Tracked `Add` plus the caller's `SaveChanges` does not emit `ON CONFLICT DO NOTHING`. A unique violation aborts the whole transaction, including the domain write. Invariant 1 still holds if enqueue runs `INSERT … ON CONFLICT DO NOTHING` on the open `PostgresDbContext` transaction and does not call `SaveChanges` itself. The singleton index has the same abort. The schedule advance has to take the schedule row `FOR UPDATE` in that transaction. `ON CONFLICT DO NOTHING` plus an unconditional `next_run_at` update drops an occurrence. `PostgresSave.ExecuteAsync` exists because a commit can succeed and lose its reply, and `CreateExecutionStrategy` will replay the delegate. The claim has to use that lost-commit check. A naive replay leases a second row. The handler stays outside that retry, as the RFC says. Success, failure, heartbeat, and cancel updates have to be `WHERE id = $id AND worker_id = $worker`. Otherwise a stolen lease still lets the old handler mark the row succeeded. Returning a row to `pending` has to clear `lease_until` and `worker_id`, or the claim predicate waits out the old lease. `next_run_at` delays belong in SQL as `now() + …`, not in the replica's clock. The idle sleep is not a Neon-safe 5-minute cap. The Neon guide says compute suspends 5 minutes after the last connection and forbids a timer that opens Postgres. A replica held at min 1 (the `aca` default, or `aca-neon` raised so cron can run) that queries every 5 minutes never goes idle. Unattended cron on Neon burns CU-hours, not only the ACA grant. While the queue is empty, do not poll. Wake the loop in-process after a local commit (`Channel` / `Task` signal). That does not touch Postgres and, on `aca-neon`, the enqueuing process is the only replica. Cross-replica wake stays the slow path. Ad-hoc work enqueued during the 60-second-to-5-minute sleep otherwise waits out that sleep. The loop is one job at a time on the web process. On `aca-neon` that process is 0.25 CPU and 0.5Gi, so a large payload or a document handler can stall or OOM the site. Store a blob key, which the feedback store already does. `(!postgres)` excludes `platform/postgres/**` and does not exclude web-spa or web-server. The page, the endpoint, and the hosted service need `#if postgres` the way `DirectoryStore` does, or `SmokeNoPostgres` still compiles them. `MapHealthChecks` on `/api/health` has no tag filter, and the DbContext check is registered untagged. `/alive` is only the `live` self check. A queue-depth gauge must not be added there.

Sidecar: `rfc/grok-architecture-ballot.md`. Subagent `01a2d120-d51a-7420-8175-3704f1413519` (recorded in `work.md`; the ballot itself says session unknown).

### Claude opus-5.6 — operations

Model: claude-opus-5-6
Session: advisor consult (no session id in the output)
Role: operations

### Claude operations — 2027-01-01

**Overall:** Sound direction, but Decision 4's sleep loop breaks invariant 8 and must change before fold-in.

**Decision 1 (library):** A — same-context enqueue, pooler-legal SQL, no second dispatcher.

**Decision 2 (lock):** D — `RunDirectoryAsync` is transaction-scoped and reads Graph before locking. Keep the literal until all replicas move together.

**Decision 3 (contract):** B — but fix the SQL and fencing below first.

**Decision 4 (topology):** Third option, "A, event-driven" — host in web-server, without the 5-minute empty poll. Neon suspends after 5 idle minutes, so that poll keeps it awake: about 182 CU-hours a month at 0.25 CU, against 100 free. Wake on a post-commit signal, the earliest job, lease or schedule time, and startup, plus a rare safety sweep.

**Decision 5 (admin):** A — no new symbol; `AdminAccess` suffices for v1.

**Anything the author missed:**
- **Stranded work:** `MinReplicas = 0` stops retries and mail too, not just cron. ACA's HTTP cooldown is 300 seconds and ignores running jobs.
- **Deploy order:** `dev deploy` migrates after deploying, so the worker must tolerate missing tables.
- **Revision overlap:** `MaxReplicas = 1` is per revision. An old worker would mark new job types `dead`; claim only known types.
- **Enqueue:** tracked EF inserts don't emit `ON CONFLICT DO NOTHING`; a duplicate key would abort the domain write. Use explicit SQL and require an open transaction.
- **Claim SQL:** it never increments `attempt` on reclaim. Retry must clear `lease_until`.
- **Fencing:** completion, failure and cancel need a per-claim token, not just `worker_id` on heartbeats.
- **Heartbeat:** `Timeout=30` with 6 retries can outlast the 60-second lease; cap it.
- **Fallback:** `DirectoryMemory` waits, whereas Postgres fails fast with a 409. `TryEnterAsync` must not wait.
- **Retention:** none is defined; Neon Free has 1 GB.
- **Unverified:** I couldn't load Neon's pooling page; the repo reference doesn't mention advisory locks.

Sidecar: `rfc/claude-operations-ballot.md`. Harness `ganda advisor consult --harness claude`, effort high.

### Codex gpt-6.3-astra — adversarial

Model: gpt-6.3-astra
Session: 01a2d121-b5f4-7613-b719-2bbca531a296
Role: adversarial

### Codex adversarial — 2027-01-01

**Overall:** Reject the current lean as written. The proposed worker violates invariant 8, and the claim protocol permits stale writers.

**Decision 1 (library):** A — Conditional. `UseLicense` does not establish mandatory license redistribution. Migration guidance does not establish runtime incompatibility with transaction pooling. Neither claim is independently verified locally. Require a pinned TickerQ license review and pooled runtime integration test before recording either as disqualifying. First-party control remains defensible.

**Decision 2 (lock):** D — Preserve directory key `7831286459201` across rolling deployments. A single commit cannot coordinate running replicas. Lease expiry permits concurrent execution by a stalled former owner. Require fencing wherever exclusive writes matter.

**Decision 3 (contract):** B — Use stable, allowlisted contract identifiers. The claim SQL never increments `attempt` or quarantines exhausted rows. Atomically count expired claims, enforce the ceiling before dispatch, and issue a fresh claim token. Require that token and leased status on every heartbeat, completion and failure. `worker_id` alone permits stale completion after reacquisition.

**Decision 4 (topology):** Hybrid A+C — Wake locally after commit and use an external wake source for unattended schedules and recovery. Five-minute empty polling violates invariant 8. Default to one coalesced catch-up. Skip can silently discard an entire weekend’s digest. Define lateness tolerance so ordinary delayed wakeups still execute.

**Decision 5 (admin):** C — `permission-ids-contracts.cs:29–31` describes `AdminAccess` as navigation audience control. `RolesListPage` requires `AdminRolesRead`. Enforce dedicated jobs permissions server-side, separating observation from mutation.

**Anything the author missed:** EF entity staging does not establish `ON CONFLICT DO NOTHING` semantics. Prove duplicate enqueue preserves the surrounding domain transaction. Test ambiguous claim commits, cancellation racing completion, and dead-job replay against an occupied singleton key.

Sidecar: `rfc/codex-adversarial-ballot.md`. Harness `ganda advisor consult --harness codex`. Codex v0.180.0, reasoning effort none (the harness refuses `--effort` on codex).

## Tally

| # | Topic | Grok 4.7 | Claude opus-5.6 | Codex gpt-6.3-astra | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | library | A | A | A (conditional) | 3–0 A. Maintainer 2027-01-01: first-party. The pooler sentence is not a runtime disqualification. |
| 2 | lock | D | D | D | 3–0 D. The directory integer stays `7831286459201` permanently (Codex). A later one-commit switch does not coordinate a rolling deploy. |
| 3 | contract | B | B | B | 3–0 B, with the fencing and SQL refinements below. |
| 4 | topology | A, and no empty poll | third option "A, event-driven" | Hybrid A+C; missed-run once | Resolved 2027-01-01 as "A, signal and delay". Empty poll rejected, 3–0. External kicker not adopted (Codex dissent). Missed-run default is once. |
| 5 | admin | A | A | C | Resolved 2027-01-01: packaging stays A. Authorization is `admin.jobs.read` and `admin.jobs.manage` (Codex, against 2–1), because `AdminAccess` is only the nav lock. |

## Resolution

Maintainer resolution on 2027-01-01. The option text above is what was voted on. This section is what the children implement. Binding rules also live in `skills/tw-background-jobs`. Claims re-checked against this worktree or the cited page are marked checked.

### Decision 1 — A, first-party

One schema `jobs` on `PostgresDbContext`. Claim with `FOR UPDATE SKIP LOCKED`. Dispatch with `TimeWarp.Mediator`. No Hangfire, TickerQ, Wolverine, Quartz, or MassTransit package.

Codex is right about the TickerQ pooler sentence. The EF doc says serializable transactions and, behind PgBouncer, session pooling or a direct connection, **at least for migrations** (checked 2027-01-01: https://tickerq.net/docs/entity-framework). That sentence does not prove the runtime cannot use the transaction pooler. `UseLicense("tickerq.tqlicense")` on that same page does not, by itself, prove a license file must be redistributed. No pooled TickerQ integration test is required, and none is a gate on this choice.

What still rules out TickerQ, Hangfire, and Wolverine, checked in this tree and on the cited pages:

- `Directory.Packages.props` pins `TimeWarp.Mediator` 15.0.0-beta.14, EF Core 11.0.1, and `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0, and it pins none of those libraries.
- `AggregateDbContext.ConfigureConventions` is sealed and always registers `AggregateVersionConvention`. TickerQ's `UseModelCustomizer` replaces `IModelCustomizer`.
- The TickerQ EF model is 18 tables, including features this template does not use. The current .NET 11 line is commercial `11.5.0-rc.1`. Community is free under a revenue test; Business starts at €2,500 per organization per year (https://license.tickerq.net/, fetched 2027-01-01). Older MIT or Apache releases are not that line.
- Hangfire core is LGPL-3.0. `Hangfire.PostgreSql` documents LGPLv3, a `lock` table, and polling. A poll on an empty queue keeps Neon compute awake (invariant 8).
- Wolverine 7.4 is MIT in the Quartz comparison and is a second mediator beside `TimeWarp.Mediator`. Its Postgres transport can `LISTEN`/`NOTIFY`, which the pooled Neon host does not support.

Quartz remains a scheduler with an ADO store. It does not enqueue on the caller's `PostgresDbContext`.

### Decision 2 — D, hybrid, and the directory key never changes

Transaction-scoped `pg_try_advisory_xact_lock` for a critical section that already commits with the work. A lease row for work that outlives one transaction. Never a session advisory lock on the pooled connection.

Checked: Neon connection pooling (https://neon.com/docs/connect/connection-pooling, page updated 2026-12-22, fetched 2027-01-01) lists session-level advisory locks as unsupported on the pooled host, with `SET`/`RESET`, `LISTEN`/`NOTIFY`, and SQL `PREPARE`/`DEALLOCATE`. It does not forbid `pg_advisory_xact_lock` or `FOR UPDATE`. `FOR UPDATE SKIP LOCKED` ends at commit, which is when PgBouncer transaction mode returns the server connection. Claude could not reload that page; the repo guide does not mention advisory locks. The fetch stands. The app string is the `-pooler` host (`skills/tw-deploy/references/azure-container-apps-neon.md`).

The directory lock value stays `7831286459201` permanently. Grok and Claude said to keep it until one commit moves every replica. Codex is right that a single commit cannot coordinate replicas during a rolling deploy: an old replica still locks the literal. Child 728-003 names a constant equal to that literal and does not change the number.

New lock names use SHA-256 of the UTF-8 name, first 8 bytes, big-endian `Int64`. `hashtext` is 32-bit and is not the derivation. A unit test lists every template name and fails on a collision.

`SmokeNoPostgres` and a missing connection string keep the process-local fallback. `DirectoryMemory.SemaphoreSlim` stays as it is: it waits. The Postgres path fails fast (`DirectoryBusyException`). Checked: `directory-store.cs` branches on whether `PostgresDbContext` was registered. The new port's `TryEnter` is fail-fast (`Wait(0)`). Child 728-003 does not change the directory memory path unless its tests show the wait can move without changing task 676.

Job execution does not hold an advisory lock. Decision 3's lease is that lock. Lease expiry still allows a stalled former owner to keep running; exclusive writes use the claim token below.

### Decision 3 — B, with the claim protocol the ballots required

The stored type is a `TimeWarp.Mediator` request that is a worker request. It is not an HTTP command. Handlers that read `ICurrentPrincipalAccessor` have no session in the worker. Checked: `update-assistant-name-contracts.cs` uses `IIdempotentCommand` as the version-conflict marker for an HTTP retry. That marker is not this table's idempotency key. Checked: `directory-sync.cs` Design reads Graph outside the write transaction.

All three reviewers caught that a tracked `Add` does not emit `ON CONFLICT DO NOTHING`. Enqueue is raw SQL `INSERT … ON CONFLICT DO NOTHING` on the caller's open `PostgresDbContext` transaction. It does not call `SaveChanges`. It does not stage an entity. A duplicate must not abort the domain write. The same statement shape covers `singleton_key`. Without an open transaction, enqueue throws.

Statuses are `pending`, `leased`, `succeeded`, `dead`, and `cancelled`. A partial unique index on `idempotency_key` where it is not null. A partial unique index on `singleton_key` where it is not null and `status` is `pending` or `leased`, so a `dead` row does not block a new enqueue. The child tests both, including that a duplicate does not roll back the domain write.

The claim is one short transaction. The handler runs outside that transaction and outside the execution-strategy retry. `PostgresSave.ExecuteAsync` exists because `CreateExecutionStrategy` replays the delegate after a commit whose reply was lost. Checked: `postgres-save-infrastructure.cs` captures `pg_current_xact_id()` after the write returns, and on retry reads `pg_xact_status` before touching the write again. Only `aborted` replays. `committed` returns. `in progress` throws and stays inside the bounded retries. Any other status fails closed. The claim uses that method, or those same checks. A missing `claim_token` is not an abort: the commit may still be running, or another worker may have replaced the token. Do not lease a second row on that evidence. After `committed`, load the row by the token this attempt stored and dispatch only when `claim_token`, `worker_id`, `status = leased`, and an unexpired `lease_until` still match this worker. Otherwise do not dispatch and do not claim a different row. Child 728-001 proves this with a lost-commit-reply test in the shape of `postgres-save-retry-tests.cs`.

The claim token is a uuid generated in the client before the statement. The claim is a CTE with `FOR UPDATE SKIP LOCKED LIMIT 1`, then `UPDATE … FROM`, then a select of rows whose new status is `leased`. The filter is the worker's `(type_name, payload_version)` pairs, not the type name alone. A known type with a payload version this build does not list, including a newer version, stays `pending`. The worker does not lease it and does not mark it `dead`. A later revision that lists the pair can claim it. Child 728-001 proves that with a mixed-version claim test. Checked: `AcaNeonCompute.MaxReplicas` is 1, and Azure Container Apps replica limits are per revision (https://learn.microsoft.com/en-us/azure/container-apps/scale-app, checked 2027-01-01), so two revisions can overlap.

Worker-owned heartbeat, success, failure, and shutdown require `WHERE id AND worker_id AND claim_token AND status = 'leased'`. `worker_id` alone permits a stale completion after another worker reacquires the row. Returning a row to `pending` clears `lease_until`, `worker_id`, `claim_token`, and `cancel_requested`. `next_run_at` and retry delays are SQL `now() + …`, not the replica clock. Due and lease comparisons use Postgres `now()`.

Operator cancellation does not use that predicate. A pending row has neither a worker id nor a claim token. Pending cancel is `WHERE id AND status = 'pending'`: set `cancelled` and clear ownership. Leased cancel only sets `cancel_requested` where `status` is still `leased`. It does not change status or ownership. The heartbeat returns that flag and cancels the handler token when it is set. The worker then completes `cancelled` under the leased predicate. Success, failure, shutdown, and that completion share the predicate, so the first commit wins and the loser updates zero rows. A success that commits first stays `succeeded`. A later claim of a row that still has `cancel_requested` completes `cancelled`, clears ownership, and does not dispatch. Children 728-001 and 728-004 prove pending cancel, and cancel racing completion.

A reclaim of an expired lease increments `attempt` inside the claim `UPDATE`. When that increment would reach 8, or the row is already at 8, the same update sets `dead`, clears ownership, and the dispatch select omits the row. A throw increments `attempt` in the failure update and sets `dead` at 8. A throw while `cancel_requested` is set completes `cancelled` and does not increment `attempt`. A shutdown that is not an operator cancel does not increment `attempt`. Dead is the quarantine. There is no second table. Full jitter is `min(15 minutes, 2 seconds * 2^attempt)`. Child 728-001 proves the ceiling with a crash-only test: expired leases, no failure update, and no dispatch of the exhausted reclaim.

The lease is 60 seconds. The heartbeat is every 20 seconds, on its own connection, with a command timeout of about 5 seconds and one try. `Timeout=30` with `Postgres__RetryCount=6` can outlast the lease. If the heartbeat times out, cancel the handler.

The worker waits on `IPendingMigrationsProbe` and does not query the job tables while migrations are pending. Checked: `EfPendingMigrationsProbe` exists, and `dev deploy` migrates after the deploy.

Rows are not `IAggregateRoot`. The claim is one `UPDATE`. `IEmailOutbox` (task 726, deferred) enqueues through this table when that task builds it. A job that reads a file stores the blob storage key, not the bytes. Checked: this tree has `IFeedbackAttachmentBlobStore` and no `IBlobStore` or `IEmailOutbox` type.

Retention runs only while the worker is already awake: delete `succeeded` and `cancelled` rows older than 14 days, `LIMIT 100`. Keep `dead` until an operator retries or cancels it, or until 30 days. Do not add a retention poll. Neon Free storage is 1 GB (`azure-container-apps-neon.md`).

### Decision 4 — "A, signal and delay"

The worker is a `BackgroundService` inside web-server only. No new Aspire resource. Checked: `program.cs` registers web, api, grpc, and ingress, and no worker. Do not change `AcaNeonCompute.MinReplicas` (0) or `MaxReplicas` (1).

All three reviewers rejected the 5-minute empty poll. It violates invariant 8. A replica that queries every 5 minutes never lets Neon suspend. At 0.25 CU that is on the order of 180 CU-hours in a 30-day month, against the 100 CU-hour Free grant.

Wake is an in-process `Channel` or `Task` signal after a local commit (no Postgres), one startup read, a discovery read, and `Task.Delay` until the earliest instant in this process's set. The queue worker's set is the earliest eligible pending `next_run_at`, the earliest eligible `lease_until`, and the next discovery instant. Eligible means the worker's supported `(type_name, payload_version)` pairs. An unsupported row is not a minimum, so an overdue unsupported job cannot pin the delay in the past or hide a later supported retry. Child 728-001 does not read `jobs.schedules`. That table does not exist until 728-002, which adds the earliest not-paused schedule instant to this set, to these reads, and to the empty-claim replacement. Recompute the job minima after enqueue, claim, failure, success, dead, and cancel, and on each startup or discovery read. Do not query during a delay that ends before the next discovery read. No `LISTEN`/`NOTIFY`, no 1-second poll, no Postgres check on `/alive`, and no queue-depth gauge that `SELECT`s on a timer.

A claim that returns no row does not keep the job instant that just fired. It reads the eligible job minima again. The next pending minimum is the earliest supported `next_run_at` strictly after Postgres `now()`, and the next lease minimum is the earliest supported `lease_until` strictly after Postgres `now()`. Child 728-001 has no schedule minimum. When both job minima are absent, its next wake is the discovery instant, and it does not claim in a loop. Child 728-002 reads the earliest not-paused schedule instant in that same replacement and puts it back in the set. A schedule already loaded is not discarded because the job claim returned nothing. The next wake is the earliest instant still in the set. The discovery instant is chosen only when no earlier job deadline and no earlier schedule deadline remain. Waiting until discovery would move a known schedule by up to 15 minutes, and a skip schedule can miss that occurrence. Child 728-002 proves the race: the worker has loaded a supported pending job due now and an unpaused schedule due one minute later; another replica cancels the job before the claim; the claim returns no row and both replacement job minima are absent; the delay is the schedule instant, not the discovery read; the occurrence is still enqueued when the missed-run policy is skip. Drive that delay with `TimeProvider`. Child 728-001 proves the mixed job case: an overdue unsupported pending job and a later supported retry. The delay is the supported instant, the worker does not spin, and the unsupported row stays `pending`.

A failure writes a future `next_run_at` and clears the lease. That instant is in the set. When it falls inside the discovery gap, the same process retries the job with no later enqueue, no schedule, and no query during that delay. Child 728-001 proves that.

The discovery instant is 15 minutes after the last startup read, discovery read, unsuccessful-claim replacement, or local commit, including when the eligible set is empty. A local commit moves it to 15 minutes after that commit, so a retry this process just wrote is not interrupted by a read. A survivor that started before another replica committed a retry or a lease loads that row on this read after the writer exits. The survivor does not restart and does not need a later enqueue. Child 728-001 proves it with two replicas and `TimeProvider`: the writer exits after the survivor's startup read, and that same survivor runs or reclaims the row. A startup read still covers a process that starts after the writer has already exited. With max replicas 1 the usual replacement is a new process. During a revision overlap the discovery read is what the already-running process uses. There is no `LISTEN`/`NOTIFY`.

A gap of 5 minutes or less is not adopted. Neon suspends 5 minutes after the last query, and that gap never lets it suspend (https://neon.com/guides/why-cron-job-keeps-neon-awake, checked 2027-01-01). The same page says a 15-minute gap still suspends. Claude's unbounded safety sweep is not adopted. The 15-minute discovery read is the adopted mechanism, because a startup snapshot alone leaves the survivor stalled after the writer exits. On `aca-neon` a quiet process that stays up pays about one third of always-on compute for these reads (about 60 CU-hours in a 30-day month at 0.25 CU), inside the 100 CU-hour grant before traffic. Default min replicas 0 means a scaled-to-zero app has no process and no read.

Codex's external kicker (Hybrid A+C) is not adopted for v1. The AppHost has no second publisher. An HTTP kicker enqueues outside the caller's transaction. An operator who needs unattended cron sets min replicas to 1. Own deadlines still fire on time, and Neon can suspend inside the discovery gap. The `aca` target publishes min replicas 1 onto Flexible Server, which does not suspend, and uses the same loop.

Azure Container Apps scale-to-zero follows HTTP, not the background loop. The same Microsoft scale document sets `cooldownPeriod` default to 300 seconds. A running job does not keep the replica, and a rollout can overlap two revisions. The lease, the supported-pair filter, and the discovery read cover a commit the writer makes after the survivor's startup read. `MinReplicas` stays 0, so nothing runs while the site is scaled to zero. That is the cost of the published default, not a reason to raise it in the template. Child 728-001's queue-only startup test passes on the queue migration alone, before 728-002 creates `jobs.schedules`.

Missed-run default is **once**: one coalesced catch-up, then advance. Skip stays opt-in for a schedule that must not run late. Grok did not object to skip. Codex did: skip as the default can drop a weekend digest. Once cannot storm. Lateness tolerance is that policy: a delayed wake still runs the one catch-up. The idempotency key is the schedule id plus the occurrence instant.

Schedule advance takes the schedule row `FOR UPDATE` in the same transaction as the occurrence insert. `ON CONFLICT DO NOTHING` plus an unconditional `next_run_at` update can drop an occurrence. Five-field cron, an IANA time zone, `timestamptz` via `TimeZoneInfo`. No directory-sync schedule. One job at a time. On `aca-neon` the process is 0.25 CPU and 0.5Gi, so a payload is a blob key.

`(!postgres)` excludes `platform/postgres/**` and does not exclude web-spa or web-server. The page, the endpoint, and the hosted service need `#if postgres`.

### Decision 5 — packaging A, authorization split

No new template symbol. The subsystem is baseline `#if postgres`. The page is `/admin/jobs`.

Authorization is not `PermissionIds.AdminAccess` and not a single `admin.jobs` id. The child adds `admin.jobs.read` and `admin.jobs.manage`. Both are `admin.*`, so they are protected core, the Administrator seed, and a `role_permissions` migration. Checked: `permission-ids-contracts.cs` Design says the admin read/manage split is the teaching surface (line 10) and that `admin.access` is the nav audience lock (line 31). `RolesListPage` uses `AdminRolesRead`. Grok and Claude voted to wait. The page cannot ship on a policy the Design region says is only the nav lock. This task does not add the ids. The page child does.

The page lists rows by status, shows the next run, retries a `dead` row (`pending`, `attempt` 0, `next_run_at` now, `cancel_requested` false), and pauses or resumes a schedule. Cancel is two writes, matching Decision 3: pending cancel terminates a `pending` row, and leased cancel only sets `cancel_requested`. It does not edit JSON, run arbitrary SQL, or delete history.

Telemetry is counters only: `jobs.claimed`, `jobs.succeeded`, `jobs.dead`, `jobs.lease_expired`, plus a span around execute. The meter and source are registered in service-defaults the way `AnalyticsMeters` is. The constant lives in `TimeWarp.Foundation.Configuration`, because service-defaults cannot reference web. Without a connection string, enqueue throws `InvalidOperationException`. Tests register a fake. `MapHealthChecks` on `/api/health` is the untagged `CanConnect` check. Do not add a gauge there. `/alive` is the live self check only.

Task 676 stays manual. Nothing here registers a directory-sync schedule or timer.

### What this task folded in, and what the children own

Folded in on task 728: this resolution, `skills/tw-background-jobs`, the Design note on `RunDirectoryAsync`, the Design note on `AcaNeonCompute`, the scale-to-zero paragraph in `skills/tw-deploy/references/azure-container-apps-neon.md`, and the persistence note in `skills/tw-aggregate-pattern`. The lock literal and `MinReplicas` are unchanged.

Children, each `Lands-with: 728`:

- 728-001 the queue, the claim, the worker loop, counters, and retention-on-wake. Startup and discovery read pending and lease deadlines only.
- 728-002 recurring schedules on that worker, including the schedule instant in the delay set and in the empty-claim replacement when that instant is sooner than discovery.
- 728-003 the named lock port. Directory sync stays manual. The integer stays `7831286459201`.
- 728-004 `/admin/jobs` and the two permission ids.

Deferred, and not filed as a kitchen: a dedicated worker host, a broker, automating task 676, a catch-up storm, adopting a job library, seconds-level cron, a queue-depth gauge, an external HTTP kicker, and the `IEmailOutbox` implementation (task 726 owns that port and must enqueue through this table).

