# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0e354436afe28fbd4c283d8c4525b32b2a119f68..46f459ba557f49ab47621d24aa7de89456e7f6eb
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/platform/postgres/job-pump-infrastructure.cs:96

Violation in round 1: a job whose handler succeeded was requeued and run again when the host was stopping. Fixed: ExecuteAsync now selects Shutdown only when the handler did not return normally, so a success is completed as succeeded during shutdown. Success_during_shutdown_stays_succeeded and Shutdown_cancellation_requeues_without_an_attempt drive JobPump through both paths and check the row status and attempt 0.

### M2 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/postgres/job-pump-infrastructure.cs:96

Opportunity in round 1: one failed heartbeat discarded a successful result. Fixed: a failed heartbeat now abandons the lease only when the handler did not succeed. A success always reaches CompleteAsync, where id, worker_id, claim_token and status leased fence a stale worker. The Design region states the new rule. Success_after_a_failed_heartbeat_stays_succeeded rejects the heartbeat with a database trigger and expects succeeded.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/postgres/postgres-save-infrastructure.cs:54

Opportunity in round 1: an enqueue whose commit reply was lost did not wake the local worker. Fixed: the context keeps the pending wake with its EF transaction id, and the committed branch of PostgresSave confirms it. The id match stops a rolled-back or aborted attempt from waking the worker. Only_committed_enqueues_signal_the_worker now loses a commit reply. The LostReply interceptor throws before JobSignal is called, so that wake can only come from the verified path.

### M4 — Severity: nit — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/job-queue-tests.cs:176

Opportunity in round 1: the test that no job-table query runs during a delay missed non-query commands and compared counts across one Task.Yield. Fixed: Commands now counts both reader and non-query commands on jobs.jobs. Clock takes the baseline when the timer is created and asserts the same count immediately before the timer fires.

### M5 — Severity: nit — Status: fixed

- Location: source/container-apps/web/platform/postgres/postgres-db-module-server.cs:13

Opportunity in round 1: two Design regions did not match the code. Fixed: the PostgresDbModule region explains why JobSignal and IJobStore are registered before the connection check and names JobWorker and JobPump. The PostgresDbContext region describes jobs.jobs and why it is not an IAggregateRoot. Enqueue_requires_a_connection resolves IJobStore without a connection string and expects InvalidOperationException. Template generation excludes that test when postgres is off.

## Reviewer notes

Reviewed the fix delta 0e354436a..46f459ba5 against M1 through M5, the task, the goal restatement and skills/tw-background-jobs, and read the full pump, store, signal, save and module files around it.

Outcome selection in JobPump is correct for each case: normal return, handler failure, shutdown, operator cancel and failed heartbeat. Completion stays fenced by the claim token and uses CancellationToken.None, so a stopping host can still record a success.

The pending wake moved from a weak table keyed by DbTransaction to a field on PostgresDbContext keyed by the EF transaction id. Normal commit, rollback, aborted replay and verified lost reply all behave correctly, and the context is not pooled, so the field cannot leak between requests. CancelAsync inside a caller transaction uses the same path.

The new attributes namespace using in web-infrastructure follows web-application, which also gets the assembly through web-domain in both source and package mode. The new registration test is excluded from generated apps without Postgres, next to the existing payment and mail entries.

The recorded results cover the changed tests. There is no template-smoke record, so the PR gate covers that. Conclusion: all five findings are fixed and there are no new findings.
