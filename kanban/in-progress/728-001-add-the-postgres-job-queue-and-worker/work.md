## Session

2027-01-01 · Implement queue and worker in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-01T17:04:14Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 356f4232-b269-4ff3-ace6-a096c59997ca, max-turns 200, artifacts verdict.json — 2027-01-01T17:08:48Z

- 2027-01-02 · Address round 1 findings M1 through M5 in the claimed worktree.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-01T17:27:20Z

## Goal (implementer restatement)

Add the Postgres job table and the web-server worker that claims and runs those jobs. The binding rules are `skills/tw-background-jobs`. The debate is task 728, Decisions 1, 3, and 4. Locate `rfc/rfc.md` with `find kanban -type f -path '*/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md'` (exactly one match). Do not re-open them.

No new NuGet package, no broker, no new Aspire resource, and no new template symbol. Do not change `AcaNeonCompute.MinReplicas` or `MaxReplicas`. Do not add a directory-sync schedule. Recurring schedules are 728-002. Do not query `jobs.schedules`. That table does not exist until 728-002. The named lock port is 728-003. The admin page and the two permission ids are 728-004.


- Add schema `jobs`, table `jobs`, on `PostgresDbContext`, as a committed EF migration. The row is not `IAggregateRoot`
- Enqueue with `INSERT … ON CONFLICT DO NOTHING` on the caller's open transaction. Do not call `SaveChanges` from enqueue and do not stage a tracked entity. Without an open transaction, or without a connection string, throw `InvalidOperationException`
- Partial unique index on `idempotency_key` where it is not null. Partial unique index on `singleton_key` where it is not null and status is `pending` or `leased`
- Test that a duplicate enqueue leaves the surrounding domain write committed, and that a `dead` singleton row does not block a new enqueue of that key
- Store a `TimeWarp.Mediator` worker request (closed type name, payload version, JSON). Do not dispatch an HTTP command. `IIdempotentCommand` is not this table's key
- Claim in one short transaction, then run the handler outside that transaction and outside the execution-strategy retry. Run the claim through `PostgresSave.ExecuteAsync`, or the same `pg_current_xact_id` and `pg_xact_status` checks. Replay only when the status is `aborted`. A `committed` attempt loads the row by the token this attempt stored and does not claim another row. `in progress` waits inside the bounded retry. Any other status fails closed. A missing token is not an abort. Before dispatch, require this worker's `claim_token`, `worker_id`, `status` `leased`, and an unexpired lease. A lost-commit-reply test follows `tests/container-apps/web/web-infrastructure-tests/postgres-save-retry-tests.cs`: the first commit reply is lost, exactly one row is leased, and a replaced token does not dispatch or lease a second job
- Claim with `FOR UPDATE SKIP LOCKED` and the worker's `(type_name, payload_version)` pairs, not the type name alone. Lease 60 seconds. A pair this worker does not list stays `pending`. Do not mark it `dead` and do not dispatch it. A mixed-version test uses one type name at two payload versions: the older worker leases only its pair and leaves the newer version `pending`, and a worker that lists the newer pair then leases it
- Worker-owned heartbeat, success, failure, and shutdown require `id`, `worker_id`, `claim_token`, and `status = 'leased'`. Returning a row to `pending` clears `lease_until`, `worker_id`, `claim_token`, and `cancel_requested`. Delays are SQL `now() + …`. Operator pending cancel is a different update: `WHERE id AND status = 'pending'`, no worker credentials, sets `cancelled`, and clears ownership. It does not cancel a leased row. Operator leased cancel only sets `cancel_requested` `WHERE id AND status = 'leased'` and does not change status or ownership. The heartbeat returns `cancel_requested` and, when true, cancels the handler token. The worker then completes `cancelled` under the leased predicate. Shutdown without that flag sets `pending`, `next_run_at` now, and does not increment `attempt`. When the flag is set, shutdown completes `cancelled` instead of requeueing. The first of success, failure, shutdown, and cancel completion to commit wins; the loser updates zero rows. A later claim of `cancel_requested` sets `cancelled`, clears ownership, does not increment `attempt`, and does not dispatch. Tests cover pending cancel leaving a leased row untouched, and cancel racing success leaving exactly one terminal status
- A throw increments `attempt` in the failure update and sets `dead` when the new attempt is 8 or more; otherwise `pending` with full jitter `min(15 minutes, 2 seconds * 2^attempt)`. A throw while `cancel_requested` is set completes `cancelled` and does not increment `attempt`. A shutdown cancel does not increment `attempt`. A reclaim increments `attempt` in the claim update. When that reclaim would reach 8, or the row is already at 8, the same update sets `dead`, clears ownership, and does not return the row for dispatch. A crash-only test reaches `dead` by expired leases with no failure update and asserts the handler was not invoked for that reclaim. There is no second dead-letter table
- Heartbeat every 20 seconds with a command timeout of about 5 seconds and one try. If it times out, cancel the handler
- Host a `BackgroundService` in web-server under `#if postgres`. Wake on an in-process signal after a local commit, one startup read, the discovery read below, and `Task.Delay` until the earliest instant in the set. Do not query during a delay that ends before the next discovery read. No `LISTEN`/`NOTIFY`, no poll every 5 minutes or less, no Postgres check on `/alive`
- The delay set is the earliest supported pending `next_run_at`, the earliest supported `lease_until`, and a discovery instant 15 minutes after the last startup read, discovery read, unsuccessful-claim replacement, or local commit. A local commit moves that instant to 15 minutes after the commit. Supported means this worker's `(type_name, payload_version)` pairs. Do not include an unsupported row. Do not read `jobs.schedules`. Recompute the job minima after enqueue, claim, failure, success, dead, and cancel, and on each startup or discovery read. A claim that returns no row replaces the set: the next pending minimum is the earliest supported `next_run_at` strictly after `now()`, the next lease minimum is the earliest supported `lease_until` strictly after `now()`, and if both are absent the next wake is the discovery instant. This worker has no schedule minimum. Do not keep the instant that just failed and do not claim in a loop. A test with one failed job whose `next_run_at` falls inside the discovery gap, and no later enqueue, runs the job again at that instant and issues no job-table query while that delay is outstanding. A two-replica test finishes the survivor's startup read, then the writer commits a retry or a lease and exits: the same survivor process, with no restart and no enqueue, loads that row on the discovery read and runs or reclaims it. Drive both delays with `TimeProvider`. A test inserts an overdue unsupported pending job and a later supported retry: the delay is the supported instant, the worker does not spin, and the unsupported row stays `pending`. A queue-only startup test runs against the queue migration with no `jobs.schedules` table and passes
- Wait on `IPendingMigrationsProbe` and do not query the job tables while a migration is pending
- While already awake, delete `succeeded` and `cancelled` rows older than 14 days, `LIMIT 100`. Keep `dead` until retry, cancel, or 30 days. No retention timer
- Register counters `jobs.claimed`, `jobs.succeeded`, `jobs.dead`, and `jobs.lease_expired`, plus an execute span. The meter name lives in `TimeWarp.Foundation.Configuration` and is registered in service-defaults. No gauge that selects the queue
- One job at a time. A file payload is a storage key, not the bytes


Statuses are `pending`, `leased`, `succeeded`, `dead`, and `cancelled`. A file job uses the existing blob-key shape (`IFeedbackAttachmentBlobStore`), not a new `IBlobStore`. When task 726 builds `IEmailOutbox`, that port enqueues through this table. This task does not build the outbox.

## Results

Add the jobs.jobs migration and a serial Postgres worker in web-server. Enqueue participates in the caller's transaction and wakes the local worker on commit. Claims use PostgresSave to resolve lost replies, then verify lease ownership before dispatching a registered mediator request. Supported request versions, expiring leases, retry deadlines and 15-minute discovery drive the worker. Operator cancellation, shutdown, bounded retention, counters and execute tracing share the same queue. A handler that returns normally still attempts token-guarded completion during shutdown or after heartbeat failure. A confirmed commit wakes the worker even if the original commit reply was lost. This change registers no application job or recurring schedule.

### How to validate

- Smoke by running `./bin/dev build`. Passed with zero warnings and zero errors.
- Run `./bin/dev test tests/container-apps/web/web-infrastructure-tests/job-queue-tests.cs tests/container-apps/web/web-infrastructure-tests/postgres-save-retry-tests.cs tests/container-apps/web/web-server-integration-tests/features/jobs/job-registration-tests.cs`. All three project test files ran through CLI class selection. None has a standalone JARIBU_MULTI guard.
- `tests/container-apps/web/web-infrastructure-tests/job-queue-tests.cs` passed 13 tests with zero skips.
- `tests/container-apps/web/web-infrastructure-tests/postgres-save-retry-tests.cs` passed 9 tests with zero skips.
- `tests/container-apps/web/web-server-integration-tests/features/jobs/job-registration-tests.cs` passed 1 test with zero skips.
- Expect duplicates to preserve the domain commit, rollback to leave no job, lost replies to lease at most one row, and cancellation and shutdown to respect the current token. The eighth expired lease ends dead. The worker runs a supported retry without a new enqueue and discovers another writer's expired lease without restarting.
- The timing tests fire TimeProvider timers and advance database eligibility separately because PostgreSQL owns now(). The test reader stands in for a registered application handler.
- `ganda repo audit --fix` passed 48 checks with zero failures and six warnings or informational entries. These covered another live task, build settings, gitignore scope, the unresolved latest TimeWarp.Mail release, workflow settings and 42 unmatched written paths.

### Round 1 fixes

- M1 and M2. Expect a normal handler return to finish as succeeded during shutdown or after a rejected heartbeat. A handler cancelled by shutdown returns to pending at attempt zero.
- M3. The context records the EF transaction identifier alongside the signal. Both the interceptor and verified commit path consume only the matching wake. The lost-reply test uses RunDirectoryAsync to exercise PostgresSave with an enqueue inside the transaction.
- M4. Compare the queue command count at timer creation and immediately before firing. Include reader and non-query commands.
- M5. Correct the module and context design notes. Resolve IJobStore without a connection and expect InvalidOperationException on enqueue. Exclude that registration test from generated apps without Postgres.

### Review

- Round 1 (general, effort 3, claude-opus-5-6) at 0e354436a: 1 bug, 2 suggestions, 2 nits, all open. Disposition pending a fix pass. The goal restatement matches the task, so no misread is recorded. Findings are in `review/round-1/`.
- Round 2 (general, effort 2, claude-opus-5-6) at 46f459ba5: M1 through M5 fixed, no new findings. Final counts: 1 bug, 2 suggestions and 2 nits fixed, 0 open, 0 wontfix. Disposition: clean after 2 rounds. Findings are in `review/round-2/`, with the framework in `review/review-framework.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Done
