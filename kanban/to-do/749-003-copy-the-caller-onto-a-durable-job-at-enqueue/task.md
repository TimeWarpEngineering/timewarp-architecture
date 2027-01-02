# Copy the caller onto a durable job at enqueue

Lands-with: 749

## Description

When a caller enqueues a durable job, copy the resolved actor, subject, delegation, and the server correlation id onto the payload, plus the job id, inside the caller's open transaction. The server mints that id once per originating transaction. It is not `Activity.TraceId`, and two transactions that share a trace keep two ids. When a schedule dispatches, write `jobs.schedules.id` into the payload as the trusted schedule id and mint a correlation id there. A worker that commits a business change reads that copy and writes `audit.events` through the port from 749-001. The job row is still deleted by retention. It is not the trail. `causation_id` and `correlation_id` stay different columns.

## Checklist

- [ ] `EnqueueAsync` generates the job id in the method and stores that same id in `jobs.jobs.id` and in the payload. The insert still requires an open Postgres transaction and still throws when there is no connection
- [ ] A user enqueue overwrites any caller fields on the request with the pair `HttpCurrentPrincipalAccessor` resolved. The interface default on `GetCurrentCallerAsync` is not a source. It overwrites `correlation_id` with the id the server minted for that transaction, from `skills/tw-audit-trail/SKILL.md`. It does not copy `Activity.TraceId` or `traceparent`. A body field and the analytics client token are not stored
- [ ] `AdvanceScheduleAsync` still copies `jobs.schedules.payload` and inserts a new `jobs.jobs.id`. That insert writes `jobs.schedules.id` into the payload, overwriting any schedule id already there, and writes the new job id the same way. It clears the actor, leaves `organization_id` null, and stores a correlation id minted at that dispatch. `JobLease` gains no schedule-id field. The worker reads the platform fields from the payload. `causation_id` on the audit row is the schedule id, not `JobLease.Key`
- [ ] The payload carries `organization_id` when the user-enqueue context is tenant-owned. A deployment-global enqueue leaves it null. A scheduled dispatch leaves it null. The worker does not read `ICurrentPrincipalAccessor` and does not replace the copied correlation id with the worker's current activity
- [ ] A test handler records one `committed` audit row from the enqueue copy. The request's own audit row and the worker row share `correlation_id`. The request row's `causation_id` is null. The worker row's `causation_id` is the job id. Deleting the job row leaves the two audit rows sharing `correlation_id`. A second dispatch after that effect committed does not write a second `committed` row. The handler is idempotent on the job id. The audit row is a consequence of the write
- [ ] A scheduled-dispatch test uses a schedule payload that already names a different schedule id. After dispatch, the leased payload's schedule id is `jobs.schedules.id`, the job id is the new `jobs.jobs.id`, and those two ids differ. The committed audit row has a null actor and a null subject, `causation_id` equal to the schedule id, and the correlation id minted at dispatch. A second run of that same job writes no second `committed` row. A later occurrence of the same schedule keeps the schedule id as `causation_id`, uses a new job id, and mints a new correlation id
- [ ] Two server transactions share one trace (`Activity.TraceId` or an inbound `traceparent`). Each mints its own `correlation_id`. Each enqueues one job. After both job rows are deleted, each request row shares `correlation_id` only with its own worker row. The two correlation ids differ. Neither id equals the shared trace id. Each worker row's `causation_id` is its own job id
- [ ] No product request implements `IJobRequest` today. This task does not add a product job. The proof is the test handler and the existing job queue tests

## Depends on

- 749-001

## Notes

The rule is `skills/tw-audit-trail/SKILL.md` and `tw-background-jobs`. `JobStore.EnqueueAsync` serializes the request as the payload (`job-store-infrastructure.cs`). Today the id is `Guid.NewGuid()` inside the SQL and is not on the payload. `AdvanceScheduleAsync` copies `jobs.schedules.payload` and generates another job id (lines 97–102). `JobLease` does not carry a schedule id.

`PostgresSave`'s lost-reply check covers the enqueue when `PostgresSave` owns that transaction. A handler runs later, outside that transaction. Do not add an idempotency key column to `audit.events`.
