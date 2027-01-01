# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0e354436afe28fbd4c283d8c4525b32b2a119f68..46f459ba557f49ab47621d24aa7de89456e7f6eb
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-pump-infrastructure.cs:96

Violation in round 1: a job whose handler succeeded was requeued and run again when the host was stopping. Fixed: ExecuteAsync now selects Shutdown only when the handler did not return normally, so a success is completed as succeeded during shutdown. Success_during_shutdown_stays_succeeded and Shutdown_cancellation_requeues_without_an_attempt drive JobPump through both paths and check the row status and attempt 0.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/job-pump-infrastructure.cs:96

Opportunity in round 1: one failed heartbeat discarded a successful result. Fixed: a failed heartbeat now abandons the lease only when the handler did not succeed. A success always reaches CompleteAsync, where id, worker_id, claim_token and status leased fence a stale worker. The Design region states the new rule. Success_after_a_failed_heartbeat_stays_succeeded rejects the heartbeat with a database trigger and expects succeeded.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/postgres-save-infrastructure.cs:54

Opportunity in round 1: an enqueue whose commit reply was lost did not wake the local worker. Fixed: the context keeps the pending wake with its EF transaction id, and the committed branch of PostgresSave confirms it. The id match stops a rolled-back or aborted attempt from waking the worker. Only_committed_enqueues_signal_the_worker now loses a commit reply. The LostReply interceptor throws before JobSignal is called, so that wake can only come from the verified path.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/job-queue-tests.cs:176

Opportunity in round 1: the test that no job-table query runs during a delay missed non-query commands and compared counts across one Task.Yield. Fixed: Commands now counts both reader and non-query commands on jobs.jobs. Clock takes the baseline when the timer is created and asserts the same count immediately before the timer fires.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/postgres-db-module-server.cs:13

Opportunity in round 1: two Design regions did not match the code. Fixed: the PostgresDbModule region explains why JobSignal and IJobStore are registered before the connection check and names JobWorker and JobPump. The PostgresDbContext region describes jobs.jobs and why it is not an IAggregateRoot. Enqueue_requires_a_connection resolves IJobStore without a connection string and expects InvalidOperationException. Template generation excludes that test when postgres is off.

## Reviewer summary

Round 2 review of the fix delta 0e354436a..46f459ba5. All five round 1 findings are fixed, and I found no new ones. The disposition is clean.

A job whose handler returns normally now stays succeeded, both when the host is stopping and after a failed heartbeat. The claim token still blocks a stale worker from completing a row another worker has reclaimed. An enqueue whose commit reply is lost now wakes the worker once PostgresSave confirms the commit. The no-query test now counts DELETE and UPDATE commands across the whole delay, and the two Design regions match the code.

This review is from reading the code and the recorded results. I ran no build, test, audit or targeted command. The implementer recorded a clean build, 13 queue tests, 9 save-retry tests and 1 registration test passing with no skips, and an audit with zero failures. The goal restatement matches the task, so there is no misread to record.

Remaining risk: the record has no template-smoke run, and this delta changes the template's exclude list for apps without Postgres. The PR gate runs SmokeDefault and builds SmokeNoPostgres, so confirm both are green before merging. I added the round 2 disposition to work.md and left it unstaged for the host.
