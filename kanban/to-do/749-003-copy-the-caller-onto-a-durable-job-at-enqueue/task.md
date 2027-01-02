# Copy the caller onto a durable job at enqueue

Lands-with: 749

## Description

When a caller enqueues a durable job, copy the resolved actor, subject, and delegation onto the payload, plus the job id, inside the caller's open transaction. A worker that commits a business change reads that copy and writes `audit.events` through the port from 749-001. The job row is still deleted by retention. It is not the trail.

## Checklist

- [ ] `EnqueueAsync` generates the job id in the method and stores that same id in `jobs.jobs.id` and in the payload. The insert still requires an open Postgres transaction and still throws when there is no connection
- [ ] A user enqueue overwrites any caller fields on the request with the pair `HttpCurrentPrincipalAccessor` resolved. The interface default on `GetCurrentCallerAsync` is not a source. A null actor is only a named platform schedule, and `causation_id` on the later audit row is that schedule id
- [ ] The payload carries `organization_id` when the enqueue context is tenant-owned. A deployment-global enqueue leaves it null. The worker does not read `ICurrentPrincipalAccessor`
- [ ] A test handler records one `committed` audit row from that copy, with the job id as `causation_id`. A second dispatch after that effect committed does not write a second `committed` row. The handler is idempotent on the job id. The audit row is a consequence of the write
- [ ] No product request implements `IJobRequest` today. This task does not add a product job. The proof is the test handler and the existing job queue tests

## Depends on

- 749-001

## Notes

The rule is `skills/tw-audit-trail/SKILL.md` and `tw-background-jobs`. `JobStore.EnqueueAsync` serializes the request as the payload (`job-store-infrastructure.cs`). Today the id is `Guid.NewGuid()` inside the SQL and is not on the payload.

`PostgresSave`'s lost-reply check covers the enqueue when `PostgresSave` owns that transaction. A handler runs later, outside that transaction. Do not add an idempotency key column to `audit.events`.
