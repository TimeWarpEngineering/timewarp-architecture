# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: fef6e87b919cec52c07e3cfa441144a072fe8504..0e354436afe28fbd4c283d8c4525b32b2a119f68
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-pump-infrastructure.cs:96

Violation. A job whose handler succeeded is requeued and runs again when the host is stopping. ExecuteAsync passes `stoppingCancellationToken.IsCancellationRequested ? JobOutcome.Shutdown : jobOutcome`, so Shutdown replaces Success as well as a cancelled handler. Trigger (produced): a deploy, restart or scale-in sends SIGTERM while a handler is running, and the handler finishes its work and returns normally. Impact: CompleteAsync sets the row to `pending` with next_run_at now, and the next process repeats finished work, such as sending a second email. The skill reserves the shutdown path for a cancelled handler and expects a success to stay `succeeded`. Fix: use Shutdown only when the handler did not succeed, for example `jobOutcome == JobOutcome.Failure && stoppingCancellationToken.IsCancellationRequested ? JobOutcome.Shutdown : jobOutcome`. Recurrence: add JobPump tests that stop the pump during a handler. One handler returns normally and its row ends `succeeded`. One handler observes the token and its row ends `pending` with attempt 0. Today Shutdown is tested only through JobStore.CompleteAsync, so the pump's choice of outcome has no test.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-pump-infrastructure.cs:94

Opportunity. One failed heartbeat discards a successful result. MonitorAsync returns false on any heartbeat exception, and ExecuteAsync then skips CompleteAsync even if the handler returned success. Trigger (produced): one heartbeat hits a connection error or the 5 second timeout near the end of a job, and the handler still completes. Impact: the row stays `leased` until it expires, then the reclaim adds an attempt and runs finished work again. CompleteAsync already requires id, worker_id, claim_token and status `leased`, so writing the success is safe: if another worker reclaimed the row, the update matches zero rows. The task and the skill ask only that a heartbeat timeout cancel the handler. The Design sentence that abandons the lease 'even if the handler returns' is the only source for discarding the result. Fix: always attempt CompleteAsync for a Success, keep abandoning the lease when the handler did not succeed after a failed heartbeat, and update that Design sentence. Recurrence: a JobPump test in which the heartbeat fails, the handler succeeds, and the row ends `succeeded`.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-signal-infrastructure.cs:22

Opportunity. An enqueue whose commit reply is lost does not wake the local worker. JobSignal wakes only from TransactionCommitted and TransactionCommittedAsync. When Postgres commits but the reply is lost, EF does not call them. PostgresSave.ExecuteAsync then reads pg_xact_status `committed` and returns without any notification. Trigger (produced): a dropped connection during the commit of a PostgresSave write that enqueued a job, the failure PostgresSave exists for. Impact: the caller sees success, but the job can wait up to 15 minutes for the discovery read, and the task requires a wake after a local commit. Fix: also override TransactionFailed and TransactionFailedAsync, and wake when the failed transaction was marked. An extra wake after a real abort costs one read. If the commit can still be in progress at that moment, signal from the `committed` branch of PostgresSave instead. Recurrence: extend Only_committed_enqueues_signal_the_worker with a commit whose reply is lost.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/job-queue-tests.cs:171

Opportunity. The proof that no job-table query runs during an outstanding delay is weaker than the checklist item. The Commands interceptor overrides only ReaderExecutingAsync, so it does not count the PruneAsync DELETE or any other non-query command on jobs.jobs. The check around line 233 compares the count across a single Task.Yield. Trigger: a later change that prunes or updates jobs.jobs during the delay without creating a timer. Impact: the test stays green while the worker breaks the rule that lets Neon suspend. Fix: also override NonQueryExecutingAsync and count jobs.jobs commands there, and take the baseline when the delay timer is created and compare it immediately before fire(). Recurrence: the stronger test is the guard.

### M5 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/postgres-db-module-server.cs:13

Opportunity. Two Design regions no longer match the code. PostgresDbModule still says that with no connection string 'the module registers NOTHING and returns', but this change registers JobSignal and an IJobStore that throws on enqueue before that return. The region also does not mention the JobPump and JobWorker registrations. The PostgresDbContext Design region describes the other non-aggregate tables it maps but not the new jobs.jobs shared-type table, or that it is not an IAggregateRoot because claims are single UPDATE statements. Trigger: the next agent reads these regions as intent, for example while adding jobs.schedules in 728-002. Impact: it could treat the early registrations as a mistake and remove them, which loses the required InvalidOperationException. Fix: correct the 'registers NOTHING' sentence, name the two registrations and why they come first, and add a short jobs.jobs entry to the PostgresDbContext Design region. Recurrence: a registration test that resolves IJobStore without a connection string and expects InvalidOperationException.

## Reviewer summary

Round 1 review of 0e354436a. The queue SQL holds up: claim, lost-reply handling through PostgresSave, pair filtering, token fencing, the attempt ceiling, cancellation and the delay set all match the task and skills/tw-background-jobs. One bug needs fixing. When the host is stopping, the worker records every finished job as Shutdown, including one whose handler succeeded, so completed work goes back to pending and runs again after each deploy or scale-in that catches it (M1). Two suggestions: a failed heartbeat throws away a successful result that the claim token would still fence safely (M2), and an enqueue whose commit reply is lost never wakes the worker, so it can wait up to 15 minutes (M3). Two nits: the no-query test does not count DELETE or UPDATE commands (M4), and two Design regions do not match the change (M5).

The findings come from reading the code. I ran no build, test, audit or targeted command. The implementer recorded a clean build, 10 passing queue tests and a passing audit. The record has no template-smoke run, so the PR gate has to cover that. The goal restatement matches the task, so there is no misread to record.

Remaining risk, not raised as a finding: after a database error, or a startup read that finds a pending migration, the worker sleeps 15 minutes unless a local commit wakes it. The Design region states that cadence for an unavailable database, and it follows the Neon polling rule. I added a round 1 review note to work.md.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
