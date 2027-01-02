---
name: tw-audit-trail
description: "**TIMEWARP SKILL** — durable business audit trail for a generated app. Who changed a record, on whose behalf, when, and which version, in the same transaction as the change. Logs, metrics, and the job table are not this trail. Invoke before adding history, an audit log, a before/after record, or attribution on a write. WHEN: audit trail, audit log, who changed, on behalf of, historical change, authorization audit, admin.audit.read."
when_to_use: audit trail, audit log, who changed this, on behalf of, historical change, before and after, authorization audit, admin.audit.read, tamper-evident log
---

# Audit trail

Accepted design from task 749. The debate record is `rfc/rfc.md` under that task. This skill is the rule.

The table and the port are not in the template yet. They land in 749-001. Role and scope replaces land in 749-002. The caller copied onto a job at enqueue lands in 749-003. Until those children merge, do not invent a second log, a `SaveChanges` interceptor, a capture trigger, or an event-sourced aggregate to stand in for them.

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
5. A null actor is only a named platform schedule. `causation_id` is that schedule id. A business post must not use a null actor.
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
| `event_id` | Database identity on PostgreSQL. A process counter in memory. |
| `occurred_at` | PostgreSQL `now()`. In memory, `TimeProvider`. That order dies with the process. |
| `actor_principal_id` | The resolved actor, or the enqueue copy. Null only for a named platform schedule. |
| `subject_principal_id` | The resolved subject. Equal to the actor when there is no delegation. |
| `delegation_id` | The resolved delegation, or null. |
| `organization_id` | Null for deployment-global rows (identity, roles, locks). The authorized tenant when the target is tenant-owned and the tenancy flag exists. Not a header that was not checked. |
| `action` | The command's `[Operation]` name, for example `principals.set-roles`. |
| `target_type`, `target_id` | The target the change applied to. |
| `target_version` | The aggregate version after the bump. Omitted for a join row and for a refusal that did not load a version. |
| `outcome` | `committed` or `refused`. |
| `reason` | Bounded text. Required only when the product marks that action. Financial post and reverse are not required until Financial says so. Period reopen is the example that is. |
| `causation_id` | Job id or schedule id when that is what caused the row. Otherwise null. |
| `correlation_id` | Omitted. web-server does not ship a request correlation id. The analytics client token is not this column. |
| `links` | Allow-listed references the command already holds: peer entry id, document reference, content hash, rule revision. Not a copy of the business amounts. |
| `before`, `after` | Only when the domain overwrites and does not keep the previous value. Role ids, permission ids, and agent scopes are this case. Journal lines are not. |

## Refusals

A `refused` row is its own commit, on a context that is not still holding the refused entities. It is evidence of an attempt. It is not evidence that business state changed. Use it for a named action that never entered a business transaction. Delegated self-escalation on `principals.set-roles` is the first of those (`delegated_self_escalation` in `delegation-rules-contracts.cs`). Ordinary validation stays in telemetry.

Committed account locks stay on `identity.account_locks`. Do not copy them here. A lock refusal may use this trail.

## Read and retention

`admin.audit.read` is the deployment permission, seeded to Administrator. Export uses the same permission and writes an audit row. The template never prunes.

When tenancy ships, a tenant-scoped query filters `organization_id` to that organization. Do not add a policy whose expression is `organization_id IS NULL OR organization_id = setting`. That shows deployment-global grants to every tenant. A permissive extra policy is OR'd with the tenant policy (`tw-tenancy`). Null organization stays off the tenant role. `admin.audit.read` is not that role.

Open, and not decided here: whether anyone may shorten a category, whether books history may ever be shortened, how a stored `reason` meets an erasure demand (do not meet it by updating the row), whether a tenant owner can read without `admin.audit.read`, and who would verify a later hash chain. Do not add the chain until someone is named.

## Jobs

Enqueue copies actor, subject, delegation, organization id when the target is tenant-owned, and the job id onto the payload, inside the caller's open transaction. The worker reads that copy. It does not read `ICurrentPrincipalAccessor`. No job queue exists without Postgres. `JobStore` throws when there is no connection or no transaction.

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

why: task 749 (2027-01-02).
