---
name: tw-audit-trail
description: "**TIMEWARP SKILL** — durable business audit trail for a generated app. Who changed a record, on whose behalf, when, and which version, in the same transaction as the change. Logs, metrics, and the job table are not this trail. Invoke before adding history, an audit log, a before/after record, or attribution on a write. WHEN: audit trail, audit log, who changed, on behalf of, historical change, authorization audit, admin.audit.read."
when_to_use: audit trail, audit log, who changed this, on behalf of, historical change, before and after, authorization audit, admin.audit.read, tamper-evident log
---

# Audit trail

Accepted design from task 749. The debate record is `rfc/rfc.md` under that task. This skill is the rule.

The table and the port are not in the template yet. They land in 749-001. Role and scope replaces land in 749-002. The caller copied onto a job at enqueue, and the schedule id copied at dispatch, land in 749-003. Until those children merge, do not invent a second log, a `SaveChanges` interceptor, a capture trigger, or an event-sourced aggregate to stand in for them.

Accounting rules stay in the application. This skill records that a change committed, who did it, and which version it was. It does not decide whether a journal balances.

## What is not the trail

- An `ILogger` line, a meter, or a span. Chat "audit" lines are this class. They omit secrets, and they still expire.
- `jobs.jobs`. Succeeded and cancelled rows may be deleted after 14 days, and dead rows after 30 days (`tw-background-jobs`). The worker has no session.
- `IIdempotentCommand`. It means a retry is safe. It does not add an idempotency key (`tw-web-api-contracts`).
- Task 468's `authorization_audit` table. It was never built. Grant history, when that product exists, uses this trail.
- Event sourcing. Task 114 axis 5 kept state-store EF.

## Invariants

1. A committed change and its audit row commit in one transaction. The port does not call `SaveChanges`. A rollback leaves no audit row. This is the same shape as job enqueue.
2. The row stores the principal ids of that moment. Display calls `ResolveSuccessorsAsync`. A merge does not rewrite the row (`IPrincipalStore`).
3. Actor and subject both come from the pair `HttpCurrentPrincipalAccessor` resolved, or from the copy taken onto a job at enqueue. They do not come from the request body, and they do not come from the interface default on `GetCurrentCallerAsync`, which forces the actor equal to the subject.
4. When `DelegationId` is null, the subject equals the actor. A null subject does not mean that. `account_locks` is the older shape and is not copied.
5. A null actor is only a named platform schedule. The subject is null on that row as well. `causation_id` is `jobs.schedules.id`, the id dispatch wrote into the payload. It is not the new `jobs.jobs.id`. A business post must not use a null actor.
6. The trail stores no API key, password, token, passkey, credential handle, or protected-secret payload. Before/after is an allow-listed shape. Unknown names are rejected. Values are not scanned for strings that "look like" secrets.
7. The template does not delete or update audit rows, and it does not prune them. On PostgreSQL a `BEFORE UPDATE OR DELETE` trigger raises. `REVOKE` does not stop the table owner, and today's login is that owner. The trigger is the control. It is not a capture trigger. The in-memory port has no update or delete method.
8. No new template symbol. `postgres` is the switch. `SmokeNoPostgres` still builds.

## Capture

The handler stages intent: action, outcome, reason when required, allow-listed before/after, and allow-listed links. It does not `Add` a tracked audit entity before `PrincipalWriteGuard`. That guard calls `ChangeTracker.Clear()` when it opens `PostgresSave`, and the store then calls `SaveChanges` inside the delegate.

`AggregateDbContext.SaveChanges` already validates aggregates and bumps `Version` on a modified root. After that bump, and after any clear, it adds the staged audit row and `base.SaveChanges` commits both. It stamps `target_version` only when the target is an aggregate root. A join row such as `PrincipalRoleAssignment` has no `Version`. The previous and new ids are the history, and `target_version` is omitted.

There is no `ISaveChangesInterceptor` and no trigger that copies row images. Raw SQL, `ExecuteUpdate`, and `ExecuteDelete` do not pass through the hook. The caller inserts the audit row on that same transaction, or the statement is on the named list below.

A lost commit reply is `PostgresSave`'s check when `PostgresSave` owns the transaction. `committed` does not run the delegate again, so the audit row is not inserted twice. `in progress` throws `TimeoutException`. Do not treat that exception as a retry this port owns. Do not add a unique command key to this table. A job handler runs outside the claim transaction and outside that strategy. Its business write is idempotent on the job id the queue already stores. The audit row is a consequence of that write.

## Row

`audit.events` is not an `IAggregateRoot`. A root would bump `Version` on the audit row. Columns:

| Column | Rule |
|---|---|
| `event_id` | Database identity on PostgreSQL, allocated at insert. A process counter in memory. Allocation order is not commit order. |
| `occurred_at` | PostgreSQL `now()`, which is `transaction_timestamp()`: the start of the transaction, not the commit. In memory, `TimeProvider`. |
| `actor_principal_id` | The resolved actor, or the enqueue copy. Null only for a named platform schedule. |
| `subject_principal_id` | The resolved subject. Equal to the actor when there is no delegation. |
| `delegation_id` | The resolved delegation, or null. |
| `organization_id` | Null for deployment-global rows (identity, roles, locks). The authorized tenant when the target is tenant-owned and the tenancy flag exists. Not a header that was not checked. |
| `action` | The command's `[Operation]` name, for example `principals.set-roles`. |
| `target_type`, `target_id` | The target the change applied to. |
| `target_version` | The aggregate version after the bump. Omitted for a join row and for a refusal that did not load a version. |
| `outcome` | `committed` or `refused`. |
| `reason` | Bounded text. Required only when the product marks that action. Financial post and reverse are not required until Financial says so. Period reopen is the example that is. |
| `causation_id` | Null when the request committed this row itself. The job id when the effect came from `EnqueueAsync`. `jobs.schedules.id` when the effect came from scheduled dispatch. |
| `correlation_id` | Required. 32 lowercase hex characters. The server assigns it. See Correlation. |
| `links` | Allow-listed references the command already holds: peer entry id, document reference, content hash, rule revision. Not a copy of the business amounts. |
| `before`, `after` | Only when the domain overwrites and does not keep the previous value. Role ids, permission ids, and agent scopes are this case. Journal lines are not. |

## Order and as-of

`event_id` is allocated when the row is inserted, which can be before the transaction commits. `occurred_at` is fixed at the start of that transaction. Two transactions can allocate and start in one order and commit in the other. Sorting the table by either column is not the order of effects. `clock_timestamp()` is not added to stand in for a commit time.

On one aggregate root, `Version` is a concurrency token (`AggregateVersionConvention` in `aggregate-version-convention.cs`). The token rejects a stale version. It does not reject every transaction that overlaps in time. Two writers that load the same original version do not both commit. One commits and stores `target_version` after the bump. The other raises `DbUpdateConcurrencyException`, the transaction rolls back, and no audit row from that writer remains. `PostgresSave` does not retry that exception. A transaction that overlaps in time and loads the version the first writer already committed is a later write of a new version, and both commit. The order of committed effects on that root is ascending `target_version` for that `target_type` and `target_id`.

As-of a clock time is not supported. As-of an aggregate is the committed row for that target whose `target_version` is the greatest one less than or equal to the requested version. Other targets are not included because their `occurred_at` is earlier. Scenario 3's close and lock of one fiscal period are two committed versions of that period. The reader orders them by `target_version`.

A join row has no version. `principals.set-roles` goes through `TrySetRoleIdsAsync`, which takes `LOCK TABLE identity.principal_roles IN SHARE ROW EXCLUSIVE MODE` until commit (`principal-write-guard-infrastructure.cs`, `LockRoleWritesAsync`), runs `canWrite`, then replaces the assignments. `SetRoleIdsUnderLockAsync` reads the current rows after that lock. A second valid writer waits, takes the lock after the first commits, and can commit. Both audit rows remain. The second row's before ids are the assignment rows read under the lock, which are the first row's after ids. A read taken before the lock is not that before image. As-of that principal is the latest committed replace of that principal. The lock serializes those writers. It does not reject the second one. `SetRoleIdsAsync` does not take that lock and is not the audited path. An audited replace of a version-less target uses a lock held until commit in the same transaction as the audit row, and it reads the current set under that lock. A version-less write with no such lock has no supported order.

That lock orders the writers who take it. It does not make `event_id` the commit order of two aggregates that never took it.

In memory the port holds one lock (`MemoryMergeBoundary`). A process counter and `TimeProvider` die with the process. The reverse-commit case is PostgreSQL. The in-memory port does not claim commit order.

## Correlation

`correlation_id` groups the audit rows of one originating server transaction with the later worker rows of jobs that transaction enqueued. `causation_id` names the job or the schedule that caused one row. A retry of that job does not change either value. The worker does not mint a new correlation id when it runs. A later HTTP request is a new originating transaction and mints its own id.

The server mints one id per originating transaction, and one id per schedule dispatch. The id is 32 lowercase hex characters. It is not `Activity.Current.TraceId`. A distributed trace, including one an inbound `traceparent` continued, can cover more than one server transaction. Two transactions that share a trace keep two correlation ids. The trace id stays on the span. This table does not store it, and it does not copy it into `correlation_id`. Sampling and expiry of that span do not unlink the audit rows, because the rows never used the trace id.

The first writer in the transaction stores the minted id where enqueue and the audit insert both read it. The mint does not query a trace store and does not read `traceparent`, `Activity.Current`, or any other client header. `EnqueueAsync` copies that stored id onto the payload. A retry of the job reuses the payload. `AdvanceScheduleAsync` mints a new id for that dispatch. That dispatch is its own originating transaction.

The request body, a field the caller set on the job, and the analytics `CorrelationId` (the client token on `AnalyticsState`) are not sources.

## Refusals

A `refused` row is its own commit, on a context that is not still holding the refused entities. It is evidence of an attempt. It is not evidence that business state changed. Use it for a named action that never entered a business transaction. Delegated self-escalation on `principals.set-roles` is the first of those (`delegated_self_escalation` in `delegation-rules-contracts.cs`). Ordinary validation stays in telemetry.

Committed account locks stay on `identity.account_locks`. Do not copy them here. A lock refusal may use this trail.

## Read and retention

`admin.audit.read` is the deployment permission, seeded to Administrator. It authorizes history, search, and export of audit rows. The template never prunes.

History returns the rows for one target. Search matches audit columns only: action, actor, subject, target, outcome, and correlation. Search does not return journal lines, document bytes, or rule lines. Export returns the same rows the caller can already read, and the export writes its own committed audit row.

As-of reconstruction is the fourth operation. It requires `admin.audit.read` for the audit row and its links, and the domain read permission for each joined record in that record's tenant. The links are entry ids, a document reference, a content hash, and a rule revision id. Audit read does not grant the journal entry, the source document, or the rule revision. A caller with audit read and without the domain read receives the pointers and not the lines or the document content. A caller with the domain read and without audit read does not receive the actor, the subject, or the links from `audit.events`.

The tenant boundary is the same for history, search, export, and the audit half of reconstruction. A tenant-scoped principal sees rows whose `organization_id` is the authorized organization. A null `organization_id` is deployment-global and is not in that result. Another organization's rows are not in that result. A deployment principal with `admin.audit.read` reads deployment-global rows, and reads a tenant's rows only when the request is authorized for that organization. Joined domain records use the domain's own tenant filter. An audit pointer does not authorize reading another tenant's entry.

Do not add a policy whose expression is `organization_id IS NULL OR organization_id = setting`. That shows deployment-global grants to every tenant. A permissive extra policy is OR'd with the tenant policy (`tw-tenancy`). Null organization stays off the tenant role. `admin.audit.read` is not that role.

A denied read writes nothing. A missing permission is not a `refused` audit row.

Open, and not decided here: whether anyone may shorten a category, whether books history may ever be shortened, how a stored `reason` meets an erasure demand (do not meet it by updating the row), whether a tenant owner can read without `admin.audit.read`, and who would verify a later hash chain. Do not add the chain until someone is named.

## Jobs

`EnqueueAsync` copies actor, subject, delegation, organization id when the target is tenant-owned, the server correlation id, and the job id onto the payload, inside the caller's open transaction. Any caller-supplied correlation value on the request is overwritten. The worker reads that copy. It does not read `ICurrentPrincipalAccessor`, and it does not replace the correlation id with the worker's current activity. The request's own audit row stores that same correlation id and a null `causation_id`. The worker's committed row stores the job id as `causation_id`. After the job row is pruned, the two audit rows still share `correlation_id`. No job queue exists without Postgres. `JobStore` throws when there is no connection or no transaction.

`AdvanceScheduleAsync` copies `jobs.schedules.payload` and inserts a new `jobs.jobs.id` (`job-store-infrastructure.cs`). `JobLease` returns that job id as `Key` and the payload, and it has no schedule id. The insert writes `jobs.schedules.id` into the payload, overwriting any schedule id already stored there, and writes the new job id the same way. It clears the actor and sets `organization_id` null. The schedule table has no organization column, so a scheduled row is deployment-global. It mints the correlation id at that dispatch and stores it on the payload. A retry of the same job reuses that payload. The worker's audit row has a null actor, `causation_id` equal to the schedule id, and that correlation id. The business write stays idempotent on the job id. A later occurrence of the same schedule has a new job id, the same schedule id, and a new correlation id.

## What already has a history

Leave these alone. Do not dual-write them into `audit.events`.

- `identity.account_locks` for a committed lock or unlock.
- `identity.account_merges` for a merge receipt.
- Feedback activity for the thread, including its own author and acting agent.
- The payments credit ledger.

## Named SQL

Unaudited on purpose: job claim, heartbeat, and completion; the ownership-guard `SELECT`; attachment byte `ExecuteUpdate` and `ExecuteDelete`.

Not covered, and not a license to copy them: `EfProfileStore.RemoveAsync` (`ExecuteDeleteAsync` with no transaction), the directory snapshot upsert, and the mail-preference insert. A new delete or replace of an audited target takes a transaction and writes the audit row in it.

## Financial posting rules

Financial 019 may persist the current posting rule and replace its lines. It must not persist an event row whose rule reference points at that mutable aggregate. The proposed model's `RuleAmounts` compares a posting to the rule's current lines. A foreign key that only blocks delete does not freeze those lines. When events are stored, they cite a revision whose lines are not replaced. That revision is Financial's. It is not this table, and 019 does not wait on this table.

The books reconstruct a reversal from the original entry, the reversing entry, and audit rows that link those ids, the document reference, the content hash, and the rule revision. The original lines stay on the original entry. The state change to reversed is the domain's correction. The audit row does not copy the amounts.

Financial 019's acceptance check, in the Financial repository: no persisted event references the mutable posting-rule aggregate whose lines `RuleAmounts` reads. Storing no events passes. A foreign key that only blocks delete of that aggregate does not pass.

The pilot stays in Financial. It is not a child of 749. Persist immutable revision A. Post an entry under A and keep the source-document reference and content hash. Replace the current rule so its live lines are B. Reconstruct the original from the original entry, revision A's lines, and that content hash. Reverse the original with those A lines and that hash. The reverse audit row cites both entry ids, revision A, and the hash. B is not the revision the reverse uses.

## In memory

The port exists when no `DbContext` is registered. Rows live in the process. Say so at the call site. `MemoryMergeBoundary.WriteAsync` is a lock, not a transaction. A test that throws before `Record` sees no audit row. Do not claim the in-memory role dictionary rolls back.

## Tests the children must show

- The role replace and its audit row commit together, and a thrown save leaves no audit row.
- `PostgresSave` lost-reply shape: one assignment change and one audit row.
- A delegated `principals.set-roles` stores the agent as actor and the human as subject, with the previous and new role ids, and no `target_version`.
- A delegated self-escalation stores `outcome = refused` and does not change assignments.
- An unknown before/after name is rejected and the business transaction rolls back with it.
- A job retry after a committed effect does not write a second `committed` row.
- `SmokeNoPostgres` builds. The in-memory port records only after `Record`, and a new process does not see the row.
- Two PostgreSQL transactions on two aggregates overlap. The one that inserts first has the lower `event_id` and the earlier `occurred_at`, and it commits second. Those columns are not the commit order. As-of each aggregate uses `target_version` (749-001).
- Two aggregate writers load the same original version. One commits an audit row at the new `target_version`. The other raises `DbUpdateConcurrencyException` and leaves no audit row. A later writer that loads the version the first already committed also commits (749-001).
- Two `TrySetRoleIdsAsync` replacements of one principal both commit. The second waits on the table lock. Its before ids are the rows read under that lock and equal the first row's after ids. As-of that principal is the second replace (749-002).
- A request commits one audit row and enqueues one job. Both carry the server correlation id minted for that transaction. The request row's `causation_id` is null. The worker row's `causation_id` is the job id. A body value and the analytics token are different and are not stored. Deleting the job row leaves the two audit rows sharing `correlation_id` (749-003).
- Two server transactions share one trace. Each mints its own `correlation_id`. Each enqueues a job. After both job rows are deleted, each request row shares `correlation_id` only with its own worker row. The two correlation ids differ, and neither equals the shared trace id (749-003).
- Without `admin.audit.read`, history, search, as-of, and export are denied and no row is written. With audit read and without the domain read, as-of returns the pointers and withholds the journal lines and the source document. A principal authorized for organization A receives none of organization B's audit rows or domain records, and receives no row whose `organization_id` is null (749-001).
- A schedule payload that names some other schedule id is dispatched with `jobs.schedules.id` in the payload and a new job id. Those ids differ. The committed row has a null actor and `causation_id` equal to the schedule id. A second run of that job writes no second committed row. A later occurrence keeps the schedule id and mints a new correlation id (749-003).

why: task 749 review round 2 M1 and M2 (2027-01-02).
