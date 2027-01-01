# RFC: Durable Background Jobs, Scheduling & Distributed Locks

## Description

Production applications built on `timewarp-architecture` regularly need durable out-of-request background work and cross-replica mutual exclusion — such as third-party API synchronization, outbound email waves, asynchronous document processing, scheduled maintenance or digests, and single-leader coordination — while fitting cleanly into the template's baseline Neon PostgreSQL + Azure Container Apps (`tw-deploy`) architecture without requiring extra broker infrastructure (Redis, RabbitMQ, or Azure Service Bus).

Today `timewarp-architecture` has no background job queue, recurring scheduler, or reusable distributed lock port:

- `source/container-apps/web/platform/postgres/postgres-db-context-infrastructure.cs` (line 129) — contains one hardcoded PostgreSQL transaction-scoped advisory lock (`SELECT pg_try_advisory_xact_lock(7831286459201)`) inside `RunDirectoryAsync` to serialize manual Microsoft 365 directory applies.
- `source/container-apps/web/features/identity/site-settings-seed-hosted-service-server.cs` and `entra-scheme-registration-log-hosted-service-server.cs` — startup-only `IHostedService` registrations; no background worker pipeline exists.
- `Directory.Packages.props` — pins zero job-queue or scheduler libraries.

This RFC designs from first principles a Postgres-backed background execution and distributed locking subsystem:

1. **Postgres-backed durable job queue & worker:** Transactional enqueue alongside domain writes, `FOR UPDATE SKIP LOCKED` worker claiming, and zero extra infrastructure beyond PostgreSQL.
2. **Recurring / cron schedules:** Deterministic recurring schedule definitions with explicit time-zone and missed-run semantics.
3. **Reusable distributed / advisory lock port:** Typed lock abstraction replacing ad-hoc magic lock numbers and supporting fail-fast and bounded-lease coordination.
4. **Retries, backoff & dead-letter handling:** Idempotency/deduplication keys, exponential backoff with jitter, poison-job quarantine, and cooperative cancellation.
5. **`/Admin` job observability & operator controls:** Inspection of queues, schedules, run history, and dead-lettered items with safe retry, cancel, and pause actions.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 728 --routine rfc`):

1. **Decision 1 — First-party Postgres-native implementation vs existing .NET job library:**
   - Evaluate a focused first-party EF Core / Npgsql queue & scheduler (`FOR UPDATE SKIP LOCKED`, `TimeWarp.Mediator` dispatch, Ramani / `TimeWarpDomain` domain modeling, native OpenTelemetry spans) against adopting **TickerQ**, **Hangfire.PostgreSql**, or **Wolverine** across licensing, dependency weight, `.NET 11` AOT/trimming readiness, schema ownership, same-transaction enqueue on `PostgresDbContext`, and Neon serverless idle behavior.
2. **Decision 2 — Distributed and advisory lock primitive design:**
   - Design the platform lock port (`IDistributedLock` / `IAdvisoryLock`): compare PostgreSQL transaction-scoped advisory locks (`pg_try_advisory_xact_lock`), session-scoped advisory locks (accounting for connection pooling / PgBouncer / Neon transaction pooler constraints), and lease-row table locks with heartbeats/TTL; define collision-resistant key derivation replacing magic 64-bit literals; and specify `SmokeNoPostgres` in-process fallback behavior.
3. **Decision 3 — Job contract, idempotency, retry/dead-letter lifecycle, and cancellation semantics:**
   - Define how jobs are typed, versioned, and serialized, how singleton/deduplication keys prevent duplicate enqueues, how retry backoff and dead-letter quarantine operate, and how worker lease heartbeats recover cleanly when an Azure Container Apps replica scales in or crashes mid-execution.
4. **Decision 4 — Aspire / Azure Container Apps multi-replica topology and Neon scale-to-zero friendliness:**
   - Decide in-process `web-server` hosting vs an optional dedicated worker host, how empty-queue polling/wake strategies avoid keeping Neon serverless compute awake unnecessarily, and how recurring cron schedules coordinate across multiple replicas without duplicate runs.
5. **Decision 5 — `/Admin` operator UI scope, authorization, and template packaging:**
   - Specify `/Admin` monitoring and control capabilities, required permissions (`PermissionIds.AdminAccess` vs granular job permissions), OpenTelemetry metrics/traces, and whether the subsystem ships as baseline `#if postgres` platform infrastructure or behind an opt-in `.template.config/template.json` flag (while preserving task `676`'s manual-only M365 directory sync behavior).

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 728 --routine rfc`):
  - Ground an evidence matrix in `source/container-apps/web/platform/postgres/`, `source/container-apps/aspire/`, `Directory.Packages.props`, `.template.config/template.json`, and `skills/tw-deploy/`.
  - Separate objective invariants (transactional enqueue atomicity with `PostgresDbContext`, Neon pooler safety, `SmokeNoPostgres` clean build/test, task `676` manual-only M365 sync preserved) from Decisions 1–5.
  - Present first-principles options, trade-offs, and an author lean for each decision.
  - Collect independent ballots from different models, including one adversarial review. Record each model and session under `## Reviewer opinions`, re-verify falsifiable PostgreSQL/Npgsql/pooler claims, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 728 --title "..."` with `Lands-with: 728` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Requiring external message brokers (Redis, RabbitMQ, Kafka, Azure Service Bus) in the baseline template.
- Multi-region active-active consensus protocols beyond a single PostgreSQL primary.
- Converting task `676`'s manual Microsoft 365 directory sync into an automated timer in the template.

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `source/container-apps/web/platform/postgres/postgres-db-context-infrastructure.cs`, `source/container-apps/aspire/`, `Directory.Packages.props`, and Neon/ACA deployment constraints
- [ ] Separate objective invariants (pooler safety, transactional enqueue, `SmokeNoPostgres` compatibility) from numbered Decisions 1–5 with first-principles options, trade-offs, and author leans in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo and PostgreSQL/Npgsql behavior
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 728 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing advisory lock site: `source/container-apps/web/platform/postgres/postgres-db-context-infrastructure.cs` (`RunDirectoryAsync`, `pg_try_advisory_xact_lock(7831286459201)`).
- Coordinate outbox / async job handoff seams with Production Email (`platform/mail`) and Shared Document Import/Export (`IBlobStore`).

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
