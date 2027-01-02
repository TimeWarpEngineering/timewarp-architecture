# RFC: Shared application audit trails and historical change tracking

**Status:** Decisions resolved and folded into `skills/tw-audit-trail/SKILL.md` on task 749 (2027-01-02). This file is the debate record. The skill is the rule. The tally adopted each author option with the refinements in **Resolution**. Invariant 7 below was withdrawn there.

**Date:** 2027-01-02
**Host:** `kanban/to-do/749-rfc-shared-application-audit-trails-and-historical-change-tracking/`

## Why this exists

TimeWarp Financial needs to answer who changed a record, on whose behalf, when, why, and what was true before and after. Diagnostic logs, metrics, and spans are sampled or expire, so they cannot be that answer. Architecture has to say what every generated application gets, and what the application still owns. Financial is the first design case. Accounting rules stay in Financial.

## Non-goals

- No runtime table, migration, handler change, or Financial edit in this task.
- No redesign of double-entry, VAT, posting mathematics, or fiscal-period legality. Those stay in the Financial model.
- No implementation of View As (task 730) or virtual mailboxes (task 737). Both may later write this trail. This RFC does not design their sessions or messages.
- No fulfillment of task 468's grant, capability-request, and delegation product. That design is not shipped. This RFC only decides where a future grant row's history goes.
- No new template symbol. The author lean uses the existing `postgres` flag.
- No event-sourcing conversion of the template. Task 114 axis 5 already chose state-store EF.
- No backfill of history from before the trail exists. Those changes stay unknown.
- No claim that an append-only table satisfies a later erasure order by itself. That policy is left open.

## Evidence matrix

Shipped means the code is on this branch (Architecture `master` at the claim). Proposed means a design or an open PR. Absent means searched and not found.

| Source | What it says | Status | Where |
|---|---|---|---|
| Financial 016 / PR #60 | Ramani books model: posting rules, journal draft/post/reverse, fiscal period open/close/lock, source documents. No actor, reason, rule version, or audit attributes. | Proposed. PR #60 is open. Not on Financial `master`. | `timewarp-financial` branch `task/016-mission-1-model-freeze-glossary-and-ramani-domain`, `source/container-apps/web/financial-models/financial-model.cs`. `work.md` there: records off, no production types, migrations, or endpoints. |
| Financial `master` | Platform Postgres (identity, feedback, payments credit ledger, profiles, secrets). No `PostingRule`, `JournalEntry`, `FiscalPeriod`, or books tables. | Shipped platform. No books. | Financial `master` `source/container-apps/web/platform/postgres/`. `financial-models/` does not exist. |
| Financial 019 | Persist the 016 posting-rule aggregate under Architecture RFC 724. Owned lines. Do not persist events unless a restrictive FK is added. Title is "Adopt strict ownership in a Financial domain model". | Proposed, to-do, depends on 016. | Financial `kanban/to-do/019-adopt-strict-ownership-in-a-financial-domain-model/task.md`. The note cites `books-model.cs` and pin `2.0.0-beta.53`. The live model file is `financial-model.cs`. Financial `master` pins the platform at `2.0.0-beta.55`. |
| 468 §2.6 item 4 | Every grant, revoke, role assignment, role-bundle change, link decision, and capability-request decision writes `authorization_audit` (`At`, `Actor`, `Subject`, `Action`, targets, `PermissionId`, source id). Actor and subject always set, equal when acting as self. `admin.audit.read`. Template keeps the log forever. | Proposed only. Task 468 changed no product code. | `kanban/done/468-design-principal-neutral-capabilities-for-humans-and-agents/design.md` lines 223–230 and 653–654. No `authorization_audit` type and no `admin.audit.read` in `source/`. |
| 678 | History is not rewritten. Records keep the principal id at the time. `MergedIntoPrincipalId` chains to the survivor for display. Merge receipt is immutable. | Shipped. | `task.md` lines 19–21 and 148–152. `source/libraries/timewarp-identity/persistence/i-principal-store.cs` lines 6–8 and 83–101. `source/container-apps/web/platform/postgres/account-merge-infrastructure.cs`. |
| 114 | Reference survey saw SaveChanges interceptors for audit stamps and domain events (Jason Taylor, FullStackHero) and said extend the existing save hook, do not add a second mechanism. Axis 5 decided state-store EF, not event sourcing. | Survey note, not adopted. Axis 5 is a decision. | `survey-synthesis.md` lines 51–54. `axis-decisions.md` lines 96–103. No `ISaveChangesInterceptor` in product `source/`. |
| 730 View As | Immutable audit of session start, reason, blocked writes, expiry, and exit. | To-do. No `rfc/rfc.md`, no code. | `kanban/to-do/730-rfc-read-only-admin-impersonation-view-as/task.md` lines 18 and 36–37. |
| 737 mailboxes | Immutable audit log of queued, approved, sent, blocked, and received agent mail. | To-do. No `rfc/rfc.md`, no code. | `kanban/to-do/737-rfc-scoped-virtual-agent-mailboxes-external-email-proxy/task.md` lines 17 and 38–39. |
| 728 jobs | Enqueue on the caller's open transaction, no `SaveChanges`. Rollback leaves no job. Worker has no session. Succeeded and cancelled rows may be deleted after 14 days. `dead` rows after 30 days. | Shipped skill and tables. No product caller of enqueue. No actor column. | `skills/tw-background-jobs/SKILL.md` lines 15, 27–31, 113. `source/container-apps/web/platform/postgres/job-store-infrastructure.cs` lines 35–40. |
| 729 tenancy | Organization filter and write stamp are accepted design, not in `source/`. Identity, roles, profiles, feedback, and the credit ledger stay deployment-global. A background payload should carry the organization id. The skill still says no queue exists. | Design folded into `skills/tw-tenancy/SKILL.md`. Implementation is 729-001 through 729-005, not done. The "no queue" sentence is stale: task 728 has since shipped. | `skills/tw-tenancy/SKILL.md` lines 18–30, 56, 104–106. |
| Save path | `AggregateDbContext.SaveChanges` validates changed aggregate roots and bumps `Version` on modified roots. It does not publish domain events. | Shipped. | `source/foundation/foundation-infrastructure/persistence/aggregate-db-context.cs` lines 7–16 and 67–84. No `IDomainEvent` under `source/`. |
| Caller | `CurrentCaller` is subject, actor, and optional `DelegationId`. Actor equals subject except on a delegated agent token. | Shipped. | `source/container-apps/web/platform/identity-host/i-current-principal-accessor-application.cs` lines 30–34 and 69–73. |
| Account locks | Append-only `identity.account_locks` in the same transaction as the flag. Actor stored. Subject stored only when the caller is delegated, otherwise null. No reason. Same desired state writes nothing. In-memory history is a process-local queue. | Shipped, specialized. | `account-lock-entry-domain.cs`. `set-account-lock-handler-application.cs` lines 33–36. `account-lock-service-application.cs` lines 9 and 20–34. `ef-account-lock-store-infrastructure.cs` lines 29–42. |
| Role grant | `SetPrincipalRoles` replaces `PrincipalRoleAssignment` rows. `SetRolePermissions` replaces the role's permission set and bumps `Role.Version`. No actor and no previous set are stored. A delegated self-escalation returns 403 before any write. | Shipped current state. No history. | `set-principal-roles-handler-application.cs` lines 56–61 and 75–80. `role-domain.cs` permission replace. |
| Feedback activity | Append-only thread. `AuthorPrincipalId` is the subject. `ActingAgentPrincipalId` is the agent when a link was used. Status and severity store from/to. Filer responses omit author ids. Display resolves the surviving account and does not rewrite the stored id. | Shipped, domain-specific. | `feedback-activity-domain.cs` lines 13–15. `feedback-contract-map-application.cs` lines 146–147. |
| Chat "audit" | `ILogger` information lines name the action and the principal. They omit the key, the suffix, and the endpoint. The durable row is one protected secret, and replace overwrites it. | Shipped logs, not a trail. | `user-chat-target-application.cs` lines 13–14 and 51–57. `site-chat-target-application.cs` lines 13–17. |
| Delegation use | `RecordDelegatedUse` stores the latest timestamp, coalesced to five minutes, plus an information log. | Shipped stamp, not a trail. | `agent-human-link-domain.cs`. `agent-token-authentication-scheme-server.cs` information log. |
| Bulk and raw SQL | `ExecuteUpdate`, `ExecuteDelete`, and `ExecuteSql` bypass the change tracker (feedback attachments, profile delete, jobs, mail preferences, directory snapshot). Ownership triggers check tree shape, not audit. | Shipped bypass. | `ef-feedback-attachment-store-infrastructure.cs`. `job-store-infrastructure.cs`. `entity-type-configuration-emitter-tree.cs`. |
| Retry | `PostgresRetryPolicy` can commit and lose the reply. `PostgresSave` checks `pg_xact_status` and does not replay a committed transaction. `DbUpdateConcurrencyException` is not retried. | Shipped. | `postgres-retry-policy-infrastructure.cs` lines 15–21. `postgres-save-infrastructure.cs`. |
| Telemetry | OpenTelemetry export when an OTLP endpoint is set. This repo sets no sampler. Chat lines use `LoggerMessage.Define`, which the redaction extension does not classify. | Shipped export. Not a system of record. | `service-defaults-extensions.cs`. `log-redaction-extensions.cs`. |

## Invariants (not up for a vote)

These are already decided by shipped code, by task 114, or by the problem statement. A ballot that needs one of them to be false is a different RFC.

1. **Logs are not the books.** An information line, a meter, or a span can be sampled or can expire. Job rows are operational and are deleted (`tw-background-jobs`: succeeded and cancelled after 14 days, dead after 30 days). Neither is a business audit trail.
2. **One transaction, or no row.** A durable audit row for a committed change is written on the same transaction as that change and does not call `SaveChanges` itself. A rollback leaves no row. This is the same rule as job enqueue (`tw-background-jobs` invariant 1).
3. **Ids at the time.** An audit row stores the principal ids of that moment. Display and routing call `ResolveSuccessorsAsync`. Nothing rewrites the stored id when accounts merge (`i-principal-store.cs` Design).
4. **State-store EF stays.** Task 114 axis 5 (Steve, 2026-07-22) chose state-store EF and declined event sourcing as the template path. This RFC does not reopen that for ordinary aggregates.
5. **Accounting stays in Financial.** Architecture records that a posting happened and which revision it cited. It does not decide whether the entry balances.
6. **Secrets stay out.** A trail must not persist an API key, a password, a token, a passkey, or a protected-secret payload. Chat logging already omits the key. The durable rule is stricter because a row outlives a log.
7. **No second save mechanism.** Withdrawn in the resolution. The survey sentence was not an adopted decision. It said to extend this save hook. Task 114's adopted persistence decision is state-store EF.

## Objective gaps (true regardless of the vote)

These are missing capabilities, not wrong behavior of a path that claims to audit.

- Nothing in `source/` writes a shared audit row. `admin.audit.read` does not exist.
- A role grant or a role-permission replacement keeps only the new set.
- A job payload has no actor, subject, delegation, or correlation column, and the worker has no `ICurrentPrincipalAccessor` session.
- Financial has no books persistence. The 016 model has no fields that answer who, on whose behalf, why, or which rule revision.
- Task 468's `authorization_audit` table was never built.
- `skills/tw-tenancy/SKILL.md` still says no queue exists. The queue shipped in task 728. That sentence is drift, not an audit decision. Fixing the sentence is a tenancy-skill edit, deferred to the tenancy work unless a later edit touches that line for this trail.

## Scenario traces

Each trace says what exists today and what the author lean records. The lean is option E / A / A / A / A in the decisions below. Reviewers who pick other options should say which trace breaks.

### 1. An agent changes a posting rule on behalf of a human

**Today.** 016 does not model this action. Actors are `OwnerOperator`, `Bookkeeper`, `BankFeed`, and `TaxAuthority`. `ReaEvent.Agent` is a string, not a principal. `PostingRule` has `Kind`, `RoundingAccountCode`, and owned lines. It has no version, editor, or effective interval (`financial-model.cs` lines 38–41 and 157–166). No such handler exists in either repo.

**Lean.** When Financial adds the handler, it reads `CurrentCaller` from the session, not from the body. The row stores actor = the agent, subject = the human, and `DelegationId` = the link. The action is the Financial operation name. The target is the rule id and the `Version` the save just wrote. Because 019's line replacement deletes the previous lines, this action is an overwrite: the row also stores the previous and new allow-listed line set (role, account code, side, basis, rounding account). It does not store a secret. Reason is the command text, bounded, when the product requires one. The insert sits on the caller's open transaction. The rule's own accounting invariants stay in Financial.

A reviewer reconstructing this change reads the audit row, then `ResolveSuccessorsAsync` if either principal was later merged. The stored ids stay the ids from that day.

### 2. Post a journal entry, then reverse it without rewriting the original lines

**Today (proposed model only).** `JournalEntry` moves `Draft` to `Posted` to `Reversed`. Posted and reversed entries refuse edit and delete. Reverse requires an open period. The original entry's **state** becomes `Reversed`. Its lines are not edited. A second `JournalEntry` is the reversing document (`Reverses` / `ReversedBy`). `CancelsOriginal` requires the new lines to match the original lines with debit and credit swapped, at the original rate (`financial-model.cs` lines 106–107 and 398–411). `RecordAndPostEvent` links a `SourceDocument` (reference and content hash) before post. A closed period refuses the post. None of this is persisted.

**Lean.** The posted entry and the reversing entry are the business history. The audit rows do not copy the amounts. They point at each entry id and version, the action (`post` or `reverse`), the actor and subject, the source-document reference and content hash the command linked, and the **rule revision** the post applied. "Rule revision" is not the live `PostingRule` row if that row's lines can still be replaced. See Decision 5 for what 019 may persist. The original lines stay on the original entry. The state change to `Reversed` is the domain's correction link, and the audit row for the reverse cites both entry ids. Reconstruction is: the two entries, their documents, and the two audit rows. It is not a replay of field diffs.

### 3. Close or lock a fiscal period

**Today (proposed).** `Open` to `Closing` to `Closed` to `Locked`. Complete-close requires no drafts and a reconciliation. Reopen from `Closed` requires `Authorized == true` on the signal. `Locked` refuses every change, including reopen (`financial-model.cs` lines 322–370). `Authorized` is a bool. It does not name a principal.

**Lean.** Close, lock, and the authorized reopen each write one committed audit row naming actor, subject, period id, the new state, and the reason the command carried. Lock is permanent in the Financial machine, so the audit row is not a substitute for that refusal. A later reader sees who closed and who locked, in commit order.

### 4. Rejected attempt

**Today.** `SetPrincipalRoles` returns 403 `delegated_self_escalation` before any read or write when a delegated caller targets itself or its human (`set-principal-roles-handler-application.cs` lines 56–61). A posted entry refuses `EditEntry`. A closed period refuses `PostEntry`. None of those refusals is a durable row. Account lock writes nothing when the flag is already in the requested state.

**Lean.** A refusal that happens before a business transaction, or a domain refusal that rolls the business transaction back, leaves no committed-change row. For an action in the audited set (role grant, role-permission change, account lock, and the Financial post, reverse, rule change, and period transition), the handler then writes a separate row with `outcome = refused`, the same actor and subject, the action, the target, and the refusal code. That row is its own committed transaction. It is evidence of an attempt. It is not evidence that the business state changed. Ordinary validation (empty body, bad length) stays in telemetry only. Repeating an account lock that is already set stays as it is today: no row.

### 5. Rolled-back transaction

**Today.** Job enqueue throws if there is no open transaction and does not call `SaveChanges`. A rollback leaves no job. `AggregateDbContext` bumps `Version` only inside `SaveChanges`. A failed save does not leave the bump committed.

**Lean.** The audit insert is a tracked or SQL insert on that same transaction, and the port does not call `SaveChanges`. The business save commits both or neither. A lost commit reply is the `PostgresSave` case: `pg_xact_status = committed` means both the business row and the audit row are already there, and the replay must not insert a second audit row. The idempotency key is the command or merge id, unique on the audit table.

### 6. Retried background job

**Today.** Claim increments `attempt`. A throw requeues until attempt 8, then `dead`. The handler runs outside the claim transaction. Nothing in `source/` enqueues a product job. A schedule copies the schedule payload, which has no caller.

**Lean.** The enqueue copies actor, subject, delegation, organization id (when tenancy is on), and the correlation id into the job payload, on the caller's transaction. The worker does not read `ICurrentPrincipalAccessor`. When the handler's own transaction commits the business change, it writes one audit row from the payload, with causation set to the job id. A retry that finds the business effect already committed writes no second committed-change row. A retry that runs only because the first attempt rolled back writes the first committed row. The job row remains operational and may be deleted on the 14-day schedule. The audit row is not deleted by that schedule.

### 7. Non-financial example: a role grant

**Today.** An administrator, or an agent acting for an administrator, calls `SetPrincipalRoles`. The store replaces the assignment rows. `Role.Version` moves when permissions change. No row records the previous set or the caller. This is the gap a reviewer can see without Financial.

**Lean.** Same transaction: one audit row, action `roles.set-principal-roles`, actor and subject from `CurrentCaller` (equal when the caller is not delegated), target principal id, before and after role-id sets, outcome `committed`. Reading it requires `admin.audit.read`. The assignment table remains current state only.

## Decision 1 — Capture

What writes the trail, and what each mechanism misses.

| Option | Tracked `SaveChanges` | `ExecuteUpdate` / `ExecuteDelete` / raw SQL | Business intent (action, reason, delegation) | Failed attempt | In-memory / no Postgres | Cost |
|---|---|---|---|---|---|---|
| A. EF `SaveChanges` interceptor or a further `AggregateDbContext` override only | Yes, row images and versions | No | No, unless the interceptor reads an ambient caller and still cannot see "why" | No. A failed save never reaches the interceptor's committed path | Only if the in-memory stores call the same port | One hook. Misses the SQL this repo already uses for jobs, attachments, and profile deletes |
| B. PostgreSQL triggers only | Yes, if the trigger is on every table | Yes | No. A trigger sees the row, not the reason. Actor requires a transaction-local setting the application still has to set. Task 729 forbids session `SET` | No | No | Every audited table needs a trigger. Schema evolution is a migration. Easy to capture a secret column by accident |
| C. Explicit application events only | Only where a handler remembers | Only where a handler remembers | Yes | Only where a handler writes a refusal | Yes, if the port has an in-memory store | Handlers forget. There is no `IDomainEvent` today |
| D. Event sourcing | The log is the state | The log is the state | Yes, if the event is the command | Yes, if refusals are events | A different store | Contradicts task 114 axis 5. Financial's model is current state plus a reversing entry, not a replay of every field |
| E. Hybrid (author lean) | The handler, or a thin command behavior, adds one audit insert to the open transaction or the same `DbContext` **before** `SaveChanges`. The port does not save. `AggregateDbContext` stays the invariant and version hook and does not grow an interceptor stack | The caller of the SQL writes the same insert on that transaction, or the write is unaudited by rule. Jobs stay unaudited as business events. Their operational row is not the trail | Yes. The command supplies action, reason, and outcome. Actor and subject come from `CurrentCaller`, never from the body | A refused audited action writes `outcome = refused` on its own transaction after the business unit has not committed | The same port. The in-memory store is for tests and the no-Postgres host. It is not durable, and the skill says so | One table, one port, no trigger, no second mechanism |

**Author lean: E.**

Triggers look attractive because this repo already bypasses the change tracker. They still cannot see a reason or a delegation, they do not exist on the in-memory host, and they widen the chance of storing a secret. An interceptor has the same intent gap and misses `ExecuteSql`. Event sourcing reopens a decision Steve already made. Explicit events alone will miss a call site. The hybrid makes the miss visible: an audited aggregate's raw SQL must insert the row on the same transaction, and a test fails when it does not. Unaudited raw SQL (job claim, ownership-guard `SELECT`, attachment bytes) stays unaudited.

Task 114 said "extend, don't multiply." Option E does not add a `SaveChanges` interceptor. The version hook remains the one save override. The audit insert is an ordinary row in the caller's unit of work.

## Decision 2 — Consistency and history

| Option | What is stored | Ordering and retries | Corrections | Attempt versus commit |
|---|---|---|---|---|
| A. Append-only attribution row (author lean) | One row per committed effect, plus a separate `refused` row for an audited action that did not commit. Payload is a pointer (target type, id, version, domain ids such as the reversing entry and the document hash). Before/after values are stored only when the domain overwrites and does not keep the previous state (role sets, a mutable posting-rule line replacement). Journal amounts stay on the journal | Database sequence and `timestamptz` from Postgres `now()` are the order. Application clocks are not. Idempotency key equals the command or job key, unique, so a lost commit reply does not double. Insert failure fails the business transaction | A correction is a new row that cites the earlier row or the domain link (`Reverses`). Rows are not updated | `outcome = committed` is a change. `outcome = refused` is an attempt. A rollback has neither. Job `attempt` is operational and is not this outcome |
| B. Tamper-evident chain now | A plus a hash of the previous row, or a signed digest | Same, plus a verifier | A broken link is detectable. It does not by itself say who may verify | Same |
| C. Reconstruct from events or snapshots | The audit log is enough to rebuild the aggregate | Needs a snapshot policy and a gap test | The reversal is just another event | Refusals bloat the log that reconstruction reads |
| D. Full before/after images always | Every column of every changed row | Large rows, schema coupled, secrets easy to copy | Images can disagree with the domain row | Same distinction, but the image of a rollback must still not be stored |

**Author lean: A.**

The books already keep the posted lines, the reversing entry, the source-document hash, and the period state. Copying those amounts into a second JSON document creates a drift bug. Overwrites that throw the previous value away (role ids, and a posting rule whose lines 019 replaces) are the case for a small allow-listed before/after. A hash chain answers a question this template does not yet have an owner for (Decision 4). It can be added later on the same append-only rows. It is not required to answer who, when, and which version.

**Failure behavior under A.**

- Insert conflict on the idempotency key after `pg_xact_status = committed`: treat as the same success. Do not insert again.
- Insert conflict because a different command reused the key: fail the request. Do not attach this change to the other row.
- `in progress` transaction status: wait inside the existing retry bound. Do not start a second audit insert.
- Any other `pg_xact_status`, including null: fail closed, matching `PostgresSave`.

## Decision 3 — Attribution

Minimum fields on the shared row, and the only allowed source for each.

| Field | Required | Authoritative source | Not a source |
|---|---|---|---|
| `event_id` | yes | Database identity | Client |
| `occurred_at` | yes | Postgres `now()` at insert | `TimeProvider`, client clock |
| `actor_principal_id` | yes | `CurrentCaller.ActorPrincipalId`, or the copy captured onto the job at enqueue | Request body, `ReaEvent.Agent` string |
| `subject_principal_id` | yes | `CurrentCaller.SubjectPrincipalId`. Equal to the actor when `DelegationId` is null | Inferred later |
| `delegation_id` | when the caller is delegated | `CurrentCaller.DelegationId` | A link id from the body |
| `organization_id` | when the tenancy flag is on and the target is tenant-owned | The authorized tenant context for that transaction | A header that was not checked against membership or a grant |
| `action` | yes | The command's stable operation name | A free-typed client string |
| `target_type`, `target_id`, `target_version` | yes for a committed change. Version omitted on a refusal that did not load a row | The aggregate id and the `Version` after this save. Refusals name the target the caller asked about | A version the client sends |
| `outcome` | yes | `committed` or `refused`, set by the handler | Guessed from HTTP status after the fact |
| `reason` | when the product marks the action as reason-required (period reopen, a grant, a future View As start) | The command, length-bounded | An unbounded document |
| `correlation_id` | yes | The request correlation, or the job id for worker work | A new random id per retry |
| `causation_id` | when work was caused by a job or an earlier audit row | Job id, or the audit id of the change being corrected | |
| `idempotency_key` | yes | The command idempotency key, or a key the handler derives for a non-idempotent command and stores for the replay | |
| `before` / `after` | only for an overwrite the domain does not retain | Allow-listed scalars the handler passes. The port rejects names and shapes on the secret denylist | A serialized entity, a protected secret, a credential |
| Display name of a principal | never stored as the identity | `ResolveSuccessorsAsync` at read time | A rewritten `actor_principal_id` |

**Option A (author lean).** The table above. Both principal ids are always present. That is task 468's rule. It is stricter than account locks, which store a null subject when the caller is not delegated (`set-account-lock-handler-application.cs` line 36). Existing `account_locks` rows stay as they are. New shared rows do not use null to mean "same as actor."

**Option B.** Copy the feedback shape: subject stored as the author, acting agent nullable. Readers must know that null means "the author acted." Feedback keeps that shape for its own thread. The shared trail does not adopt it, because a lock row and a feedback row would then mean different things by null.

**Option C.** Store only the actor. "On whose behalf" is lost for every delegated call. This fails the Financial question.

**Author lean: A.**

Tenant-owned business events carry `organization_id` once task 729's context exists. Until that flag exists, the column is null. Role grants, account locks, and other deployment-global identity events stay deployment-global even after the flag exists (`tw-tenancy`: identity and roles are not tenant-safe). A cross-tenant grant use remains the use-record task 729-005 already specifies. It is not a second trail.

A worker that commits a change uses the ids copied at enqueue. It must not attribute the change to the worker process. A schedule that fires with no captured caller stores a null actor only when the schedule is a platform timer with a named schedule id in `causation_id`. A Financial post must not use that null. Posting from a job is allowed only when the payload carries the original caller.

## Decision 4 — Access and lifecycle

| Option | Who can read | Retention | Deletion and erasure | Integrity |
|---|---|---|---|---|
| A. Deployment permission, no template prune (author lean) | `admin.audit.read`, seeded to Administrator, same spelling task 468 proposed. Export is the same permission and itself writes an audit row. When tenancy ships, a tenant request filters to that organization. A tenant owner does not get a separate permission in this design | The template never deletes audit rows. There is no prune job. An application may name a category whose retention is shorter only by a later policy task. Financial books history is the category that stays for the life of the books. 468's "forever, no pruning in the template" is this default | No `UPDATE` and no `DELETE` from the application role on this table. A business delete is a new audit row. Erasure of personal text already stored is an open owner question. The way to avoid it is to store ids, not free text, except a bounded reason where the product requires one | Not a hash chain. The application role's lack of update and delete is the control. Who runs a later verifier is open |
| B. 468 literally | A separate `authorization_audit` only, `admin.audit.read` | Forever, and no application category may shorten anything | Never delete | Unspecified |
| C. Short default | Same permission | A template job deletes rows after a fixed age unless a hold flag is set | Deletes rows | Weaker than A |

**Author lean: A.**

Option B builds a second forever-log for a grant product that is not shipped, and it says nothing about a journal entry. Option C deletes the Financial answer on a timer. The reconciliation with 468 is: the template still does not prune, and a future application policy may shorten a named non-books category only by an explicit later task. This RFC does not authorize that task's behavior.

**Redaction.** The port refuses an insert whose before/after payload contains a denylisted name (`apiKey`, `password`, `token`, `secret`, `handle`, and the protected-secret ciphertext) or a value that looks like a credential. Handlers pass allow-listed fields. Audience redaction, such as the filer's feedback view omitting author ids, stays in the query that builds the response. The stored row keeps the ids.

**Tenant isolation.** Audit rows for tenant-owned targets use the same organization filter and write stamp as those targets, once 729-003 exists. Until then there is no tenant. `IgnoreQueryFilters` and raw SQL on the audit table are not a read API. Cross-tenant grant scopes do not include audit read unless a future scope says so. Default is no.

**Open owner questions (not closed by this ballot).**

1. May anyone shorten retention for a category, and may books history ever be shortened? The lean is that the template does not, and books history is not shortened. A person still has to confirm that as policy.
2. If a bounded reason contains personal data and an erasure demand arrives, is the answer crypto-shredding, a refusing the demand for the books category, or a ban on free-text reasons? This RFC does not pick a mechanism. It forbids solving it by updating the row in place.
3. Should a tenant owner read that organization's audit without holding deployment `admin.audit.read`? Task 729 deferred custom per-tenant permission bundles. This RFC does not invent one.
4. Who, if anyone, is the integrity verifier once a hash chain exists? No verifier is named, so Decision 2 does not build the chain.

## Decision 5 — Adoption

| Option | What lands in the template | Postgres off | Existing apps | Before Financial 019 |
|---|---|---|---|---|
| A. Smallest port (author lean) | One skill. One `audit.events` table on `PostgresDbContext` when `postgres` is on. Not an `IAggregateRoot` (a root would bump `Version` on the audit row). One port, `Record`, which inserts and does not call `SaveChanges`. In-memory implementation when no `DbContext` is registered. No generator. No new `template.json` symbol. `account_locks`, feedback activity, `account_merges`, and the credit ledger stay their own histories. The first shared consumer is the role grant and the role-permission replacement. Job enqueue gains a place to carry the captured caller. 730 and 737 call this port later instead of inventing a log | The port exists. Rows live in the process. The skill says they die with the process. `SmokeNoPostgres` still builds | New table, empty. No backfill | 019 may persist the current `PostingRule` and replace its lines. It must not persist `ReaEvent` rows that point at that mutable rule. A historical post cites an immutable revision (a new rule row that is never line-replaced, or a content hash stored on the event). That revision is Financial's, built when events are persisted, not a blocker for 019's current-rule table |
| B. New `audit` template flag | Same, behind a flag | Flag off compiles the port out | Flag matrix grows | Same constraint |
| C. Generate the trail from class models | A generator emits a row for every aggregate change | Generator output on every host | Every existing aggregate starts emitting | 019 waits for the generator |
| D. Block 019 on the audit table | No Financial persistence until Architecture ships the table | | | 019 waits |

**Author lean: A.**

A flag is justified when the feature changes every business table (tenancy). An empty audit table does not. A generator that emits full images reintroduces Decision 2 option D and will copy secrets the first time a secret-shaped property is mapped. Blocking 019 on the table delays a persistence task that, as written, does not store events. The constraint that matters before 019 is the foreign key, not the audit migration.

019's card says: if events are persisted, a referenced rule cannot be deleted. Line replacement is still allowed, and `RuleAmounts` in the 016 model compares a posting to the rule's **current** lines (`financial-model.cs` line 154). A restrictive delete-FK does not preserve the rule the entry was posted with. So the gate is: 019 documents that events are not stored, which the card already allows, and it does not add `ReaEvent.Rule` as a foreign key to the mutable aggregate. When Financial persists events, the citation is a revision that line replacement cannot change. Architecture does not build that revision. Financial does.

**Tests that prove the lean, on the implementation children, not on this task.**

- A business save and its audit insert commit together, and a thrown save leaves no audit row.
- A lost commit reply (`PostgresSave` shape) leaves one business row and one audit row.
- A delegated role grant stores the agent as actor and the human as subject, and the previous and new role ids.
- A refused delegated self-escalation stores `outcome = refused` and does not change assignments.
- A payload that contains a denylisted secret name is rejected and the business transaction rolls back with it.
- A job retry after a committed effect does not write a second `committed` row.
- `SmokeNoPostgres` builds, and the in-memory port records a row that a new process does not see.

**Rollout.**

1. This task folds the skill.
2. A child adds the port, the table, the permission, and the tests above that do not need a role handler.
3. A child records `SetPrincipalRoles` and `SetRolePermissions` on that port.
4. A child carries the caller on job enqueue.
5. Financial, in its own repo, persists posting rules under 019 without an event foreign key, then later cites an immutable rule revision when it persists events. That work is not a child of this Architecture task.

## Author recommendations

1. Capture with the hybrid in Decision 1 E. No interceptor stack, no triggers, no event sourcing.
2. Append-only pointer rows. Before/after only for overwrites. No hash chain yet.
3. Actor and subject always, from `CurrentCaller` or from the enqueue copy. Never rewrite ids.
4. `admin.audit.read`. The template does not prune. Do not store secrets. Leave erasure, tenant-owner read, and the verifier unnamed.
5. One port, no new flag, role grant as the first consumer, 019 not blocked if it does not point events at a mutable rule.

## Reviewer opinions

### grok-reviewer-capture — 2027-01-02
**Overall:** E and A are the right shapes, but as written they do not cover tracked saves, raw SQL, refusals, or the no-Postgres host.
**Decision 1 (Capture):** E — Hybrid, refined — No interceptor, no triggers, and no event sourcing. The insert has to commit inside the transaction the store already owns. `TrySetRoleIdsAsync` calls `SaveChangesAsync` at `ef-principal-role-store-infrastructure.cs` line 109, and `PrincipalWriteGuard.ExecuteAsync` commits through `PostgresSave` unless `CurrentTransaction` is already set (`principal-write-guard-infrastructure.cs` lines 98–107). A handler call, or a behavior that runs after that returns, is a second transaction and breaks invariant 2. Those stores also call `ChangeTracker.Clear()` inside the delegate (`ef-role-store-infrastructure.cs` line 37, `principal-write-guard-infrastructure.cs` line 105), so a tracked audit entity added before the handler is dropped. `AggregateDbContext` bumps `Version` only inside `SaveChanges` (`aggregate-db-context.cs` lines 71–72), so "version after this save" is known only after that call and before commit. Raw SQL stays caller-written, and each current bypass is either audited with a test or named unaudited. The named unaudited set is job claim, the ownership-guard `SELECT`, and attachment bytes. Profile `ExecuteDelete` (`ef-profile-store-infrastructure.cs` line 56), the directory-snapshot upsert, mail-preference `INSERT`, and feedback attachment `ExecuteUpdate` are none of those. A refused row on its own commit is right only for a named action that never entered the business transaction.
**Decision 2 (Consistency and history):** A — Append-only attribution row, refined — Pointer rows, before/after only for overwrites, no hash chain. Sequence and `now()` exist only on Postgres. The in-memory port needs a process counter and `TimeProvider`, and the skill must say that order dies with the process. Do not copy "wait inside the retry bound" onto this port: `PostgresSave` throws `TimeoutException` on `in progress` (`postgres-save-infrastructure.cs` line 60) and `PostgresRetryPolicy.Configure` only calls `EnableRetryOnFailure` (line 54). Nothing in this repo shows that exception is in the retry set.
**Decision 3 (Attribution):** A — Both principal ids always, refined — Actor and subject come from `CurrentCaller` or the enqueue copy, never the body, and ids are not rewritten. `target_version` cannot be required for the first consumer: `PrincipalRoleAssignment` has no `Version`. A join-row replace stores the before/after role ids and omits version. `occurred_at` on the no-Postgres host cannot be Postgres `now()`. A null actor stays limited to a named platform schedule. Existing `account_locks` rows still store a null subject when the caller is not delegated (`set-account-lock-handler-application.cs` line 36).
**Decision 4 (Access and lifecycle):** A — Deployment permission, no template prune — `admin.audit.read`, no template delete, and no application `UPDATE` or `DELETE`. Erasure, tenant-owner read, and a verifier stay open. The grant is Postgres-only. The in-memory list is append-only only if the port has no other write.
**Decision 5 (Adoption):** A — Smallest port, refined — No new flag, no generator, and 019 is not blocked when it stores no events and does not point `ReaEvent.Rule` at the mutable rule. `RuleAmounts` really does compare a posting to the live rule lines (`financial-model.cs` line 154). The rollout still has to add four things the test list does not prove. The role child must open the transaction before the store write and insert before commit, with a lost-reply test. Every `ExecuteUpdate`, `ExecuteDelete`, and `ExecuteSql` business write needs an audited-or-not decision. None of the listed tests covers one. Scenario 4 puts account lock in the shared audited set, while rollout leaves `account_locks` as its own history and the only refusal test is delegated self-escalation. `SmokeNoPostgres` must show that a thrown in-memory save leaves no audit row. "A new process does not see the row" does not prove that. `InMemoryPrincipalRoleStore` assigns the dictionary inside `MemoryMergeBoundary.WriteAsync`, which is a lock and not a rollback (`account-merger-application.cs` lines 37–50). Job caller-capture is Postgres-only: `JobStore` throws when there is no connection or no transaction (`job-store-infrastructure.cs` lines 23 and 29–32).
**Anything the author missed:** The directory-snapshot bypass is not in the three cited files. The upsert is `postgres-db-context-infrastructure.cs` lines 216–218. `entity-type-configuration-emitter-tree.cs` lines 32–48 are ownership triggers, which is what that citation actually shows. `job-store-infrastructure.cs` lines 35–40 are the `INSERT`. The open-transaction throw is lines 29–33. In `skills/tw-background-jobs/SKILL.md`, "no session" is line 25, not lines 27–31. Lines 15 and 113 match the enqueue and retention claims. `ReopenPeriod(bool Authorized)` is `financial-model.cs` line 317. Lines 322–370 are the machine, including `When(Authorized)` at line 353. Status and severity from/to are `feedback-activity-domain.cs` lines 9–10. Lines 13–15 are only the actor and subject comment. `set-principal-roles-handler-application.cs` lines 56–61 return the guard result. The `delegated_self_escalation` title is `delegation-rules-contracts.cs` line 53, and the handler Design states it at lines 14–16. Checked and holding: `aggregate-db-context.cs` lines 7–16 and 67–84, `CurrentCaller` at lines 69–73, `i-principal-store.cs` lines 6–8, tenancy skill line 56 and lines 104–106, axis 5 at `axis-decisions.md` lines 100–103, and Financial `master` platform pin `2.0.0-beta.55`.

### grok-reviewer-history — 2027-01-02
**Overall:** The lean is right: a role grant is reconstructable only from before/after role ids on the shared row, and a journal reversal is reconstructable only together with the immutable journal entries, which Decision 3 does not fully point at.
**Decision 1 (Capture):** E. Hybrid — An interceptor misses `ExecuteSql` and still cannot see reason or delegation. Triggers cannot either, and `tw-tenancy` forbids session `SET`. Event sourcing reopens task 114. Refinement: the insert has to join the transaction that already commits, because `TrySetRoleIdsAsync` calls `SaveChanges` inside `PrincipalWriteGuard` and the lock store commits inside `PostgresSave`, not a save the handler makes afterward.
**Decision 2 (Consistency and history):** A. Append-only attribution row — Posted and reversed entries refuse edit and delete (`financial-model.cs` 398–411). `CancelsOriginal` (106–107) keeps the original lines and checks the second entry's swapped lines, so copying amounts would drift. The role table does not: `SetRoleIdsUnderLockAsync` removes the old assignments. Refinement: store previous and new role ids, and name the reverse's peer entry id, document reference, content hash, and rule-revision citation as pointers. `RuleAmounts` (line 154) compares the posting to live `Rule.Lines`. 019 only requires that a replacement remove obsolete lines, and its restrictive foreign key does not freeze them.
**Decision 3 (Attribution):** A. Both principal ids, from `CurrentCaller` or the enqueue copy — That matches task 468 (both ids on every row, equal when acting as self) and `CurrentCaller`. Do not copy account locks. The admin path stores a subject only when delegated (`set-account-lock-handler-application.cs` line 36). `FromSync` stores neither actor nor subject. Refinement: the field table's required actor contradicts the platform-timer null, and a Financial post must not use that null. The shipped role action is `principals.set-roles`, not `roles.set-principal-roles`. `SetPrincipalRoles` is `ICommand`, not `IIdempotentCommand`, so it has no command idempotency key.
**Decision 4 (Access and lifecycle):** A. Deployment permission, no template prune — Option B never records a journal. Option C deletes the books answer on a timer. Leaving erasure and the verifier unnamed is consistent with not hashing the chain yet.
**Decision 5 (Adoption):** A. Smallest port — Do not block 019. Its card persists the current rule and, if events exist, a foreign key that only stops delete. It must not point `ReaEvent.Rule` at that mutable aggregate. The immutable revision is Financial's when events are stored. No new flag.
**Anything the author missed:** A permission replacement (`PermissionList.Clear` in `SetPermissions`) and `SetAgentScopes` throw away the previous set, and the lean never puts those ids in before/after, so those two are not reconstructable. Decision 3 has no column for the peer entry, document hash, or rule revision that scenario 2 and Decision 2 require, so the audit row alone cannot reconstruct a reversal. Post and reverse are not reason-required, so "why" is optional for the Financial case. No request correlation id is shipped. The analytics `CorrelationId` is a client token. Committed locks stay on `account_locks`, while scenario 4 also writes lock refusals to the shared trail. 019's `books-model.cs` line numbers are stale, as the RFC says. The live model is `financial-model.cs`, and Financial `master` is pinned at `2.0.0-beta.55`.

### grok-reviewer-adversarial — 2027-01-02
**Overall:** E/A/A/A/A survives only if the insert is enlisted inside the existing save, the idempotency story stops inventing a command key, and append-only is a trigger. As written, the first consumer commits the grant without the audit row, and the stated integrity control does not exist.
**Decision 1 (Capture):** E (hybrid), refined — The insert has to be added inside `AggregateDbContext.SaveChanges` after `IncrementModifiedVersions` (`aggregate-db-context.cs` lines 67–84 and 280–300), from intent the handler staged (action, reason, allow-listed before-image). A handler insert before `SaveChanges` cannot store "the Version the save just wrote," and `PrincipalWriteGuard` `ChangeTracker.Clear()`s at the start of `PostgresSave.ExecuteAsync` (`principal-write-guard-infrastructure.cs` lines 98–106) while `SetRoleIdsUnderLockAsync` already calls `SaveChanges` inside that delegate (`ef-principal-role-store-infrastructure.cs` line 109). Staging the row in the handler either drops it or commits it later. Strongest alternative was A (extend that same hook and nothing else). A alone still cannot see a reason, and it still misses `ExecuteUpdate` / `ExecuteDelete` / `ExecuteSql`. B still cannot see a reason or a delegation, and it does not exist on the in-memory host. Invariant 7 misuses the survey: the evidence matrix says the note was not adopted, and `survey-synthesis.md` line 54 says extend the save hook for audit stamps, which is A, not "handlers insert and the hook stays untouched." Raw SQL stays explicit on the caller's transaction. Unaudited-by-rule must name the statements. It must not be the default for a business delete.
**Decision 2 (Consistency and history):** A (append-only pointer), refined — Pointers plus before/after only for overwrites is right. Journal amounts stay on the journal. `RuleAmounts` really does read the live `Rule.Lines` (`financial-model.cs` line 154). A hash chain (B) does not win: no verifier is named, and a chain does not fix a double apply. The failure text is wrong in two places. There is no command idempotency key. `IIdempotentCommand` "does not add an idempotency key or deduplication" (`neutral-operations.md` lines 39–41). `SetPrincipalRoles` is `ICommand` (`set-principal-roles-contracts.cs` line 36). `PostgresSave` runs the `pg_xact_status` check only when it owns the transaction (`postgres-save-infrastructure.cs` lines 23–27). A unique violation inside that transaction aborts the business write. "Treat the conflict as success" has to be `INSERT … ON CONFLICT DO NOTHING` after comparing action, target, and caller, and it has to happen before other writes in the same transaction. A different command that reuses the key fails closed before the business write. A job retry is not saved by the audit key. The handler runs outside the claim and outside the execution strategy (`job-pump-infrastructure.cs` lines 81–92, `tw-background-jobs`). The business write has to be idempotent on the job id the queue already stores. The audit row is a consequence, not the detector.
**Decision 3 (Attribution):** A (actor and subject always), refined — Both ids, equal when `DelegationId` is null, matches `CurrentCaller` (`i-current-principal-accessor-application.cs` lines 69–73) and is stricter than account locks, which store a null subject (`set-account-lock-handler-application.cs` line 36). B makes null mean a different thing on each table. C drops "on whose behalf." Do not trust the interface default body (lines 60–65). It forces actor = subject and a null delegation. Only the HTTP accessor's resolved pair, or the copy taken at enqueue, is a source. `target_version` cannot be required for every committed row. `PrincipalRoleAssignment` is not an aggregate and has no `Version`. Omit it on a join-row replace. The before/after sets are the history. `organization_id` null is not a tenant filter. Under the accepted tenancy policy a missing setting matches nothing, and a permissive `IS NULL OR organization_id = setting` ORs with every tenant policy (`tw-tenancy` lines 28–32). Deployment-global rows (role grants, locks) stay off that policy. Tenant rows use the tenant filter. A platform timer may store a null actor only with a named schedule id in `causation_id`. A Financial post may not.
**Decision 4 (Access and lifecycle):** A (`admin.audit.read`, template never prunes), refined — B is a grant log for a product that is not shipped. C deletes the books answer on a timer. The integrity sentence is false today. `AddPostgres` creates no second login, and row-level security is not protection on today's logins (`tw-tenancy` lines 24–25). The table owner is not stopped by `REVOKE UPDATE, DELETE`. The control that works before 729-003 is a `BEFORE UPDATE OR DELETE` trigger that raises. That is not capture-by-trigger (Decision 1 B) and it is not a hash chain. A bounded `reason` is free text. The before/after denylist does not cover it, and a name denylist does not cover a secret under another property. The port accepts an allow-listed shape and rejects unknown names. It does not scan values for things that "look like" credentials. A refusal row uses a cleared context. The same `DbContext` still holding the refused change will commit that change with the refusal.
**Decision 5 (Adoption):** A (smallest port), refined — No new flag, no generator, do not block 019. 019 already allows "do not persist events" (`task.md` checklist item 3), and a delete-FK would not freeze lines that `RuleAmounts` reads live. The port still does not call `SaveChanges`. The child that records `SetPrincipalRoles` and `SetRolePermissions` stages the row inside the store write, after the tracker clear, so `PostgresSave` commits one transaction. Scenario 7's action `roles.set-principal-roles` is not an operation name. The contract is `principals.set-roles`. Permissions are `roles.set-permissions`. `EfProfileStore.RemoveAsync` is `ExecuteDeleteAsync` with no transaction (`ef-profile-store-infrastructure.cs` lines 53–56). That is a business delete. Decision 4 says a business delete is a new audit row, and the unaudited-SQL list does not name it. Either the profile delete is in the audited set, on one transaction, or the skill says this erasure path has no trail.
**Anything the author missed:** Invariant 7 is not an invariant. It quotes an unadopted survey line to forbid the hook that line told you to extend, and the lean then requires a `target_version` the first consumer's rows do not have. Fix the enlistment and drop the invented command key. Do not add a sixth mechanism.

## Tally

All three reviewers chose the author's option on every decision. The shared refinements below are the agreement. Claims a reviewer added were checked against the files named in the resolution before they were accepted.

| # | Topic | grok-reviewer-capture | grok-reviewer-history | grok-reviewer-adversarial | Status |
|---|-------|----------------------|----------------------|---------------------------|--------|
| 1 | Capture | E, refined | E, refined | E, refined | 3–0 E, refinements adopted 2027-01-02 |
| 2 | Consistency and history | A, refined | A, refined | A, refined | 3–0 A, refinements adopted 2027-01-02 |
| 3 | Attribution | A, refined | A, refined | A, refined | 3–0 A, refinements adopted 2027-01-02 |
| 4 | Access and lifecycle | A | A | A, refined | 3–0 A, integrity refinement adopted 2027-01-02 |
| 5 | Adoption | A, refined | A | A, refined | 3–0 A, 019 stays unblocked 2027-01-02 |

## Resolution

Maintainer resolution on task 749, 2027-01-02, after re-reading the cited code. No reviewer picked a different option letter. These refinements are what the skill records.

**Enlistment.** A tracked audit row is added inside the save that already commits the business write, after `ChangeTracker.Clear()` and after `IncrementModifiedVersions`. The handler stages intent on the context. It does not `Add` a tracked audit entity before `PrincipalWriteGuard`, because that guard clears the tracker (`principal-write-guard-infrastructure.cs` lines 103–106) and `SetRoleIdsUnderLockAsync` then calls `SaveChangesAsync` (`ef-principal-role-store-infrastructure.cs` line 109). `AggregateDbContext` stamps `target_version` from the version it just assigned, for an aggregate root only, then `base.SaveChanges` commits the business rows and the audit row together. The port does not call `SaveChanges`. Raw SQL that bypasses the tracker inserts its own audit row on that same transaction. This is still option E. Option A alone cannot see a reason. Option B still cannot.

**No invented idempotency key.** `IIdempotentCommand` does not add a key (`skills/tw-web-api-contracts/references/neutral-operations.md` lines 39–41). `SetPrincipalRoles` is `ICommand` (`set-principal-roles-contracts.cs` line 36). A lost reply on a transaction `PostgresSave` owns does not replay the delegate when `pg_xact_status` is `committed` (`postgres-save-infrastructure.cs` lines 46–55). The audit row is in that transaction, so it is not inserted twice. `in progress` throws `TimeoutException` (line 60). This design does not claim the retry policy catches that exception. A job handler runs outside the claim and outside that strategy. Its business write is idempotent on the job id the queue already stores. The audit row follows that write. It is not the detector. There is no required `idempotency_key` column on `audit.events`.

**Version.** `PrincipalRoleAssignment` has no `Version` (`principal-role-assignment-domain.cs`). `principals.set-roles` stores the previous and new role ids and omits `target_version`. `roles.set-permissions` and `roles.set-agent-scopes` are the same overwrite. `SetPermissions` clears `PermissionList` (`role-domain.cs` lines 89–96). Those two store previous and new ids, and `target_version` is the role version after the bump. `principals.set-agent-scopes` is the same class of replace and is in the same child.

**Pointers.** Reconstruction of a reversal is the two journal entries plus audit rows that name the peer entry id, the source-document reference, the content hash, and the rule revision. Those are allow-listed links. They are not a copy of the amounts. The audit row alone is not the journal.

**Caller source.** The source is the pair `HttpCurrentPrincipalAccessor` resolved, or the copy taken at enqueue. The interface default on `GetCurrentCallerAsync` (`i-current-principal-accessor-application.cs` lines 60–65) forces actor equal to subject and is not a source. A null actor is only a named platform schedule, with that schedule id in `causation_id`. A Financial post must not use it.

**Action names.** The role grant is `principals.set-roles`. Permission replacement is `roles.set-permissions`. Scope replacement is `roles.set-agent-scopes`. The scenario text `roles.set-principal-roles` was wrong.

**Correlation.** web-server does not ship a request correlation id. The analytics `CorrelationId` is a client token and is not this field. `correlation_id` is omitted until the host has a trace id. A worker commit may store the job id as `causation_id`.

**Reason.** The column is bounded. It is required only when the product marks the action. Post and reverse are not reason-required until Financial says so. Period reopen is the example that is. Financial choosing which books actions require a reason is an owner decision, left open.

**Refusals.** A refusal row is committed only for a named action that did not leave a business transaction open, on a context that does not still hold the refused entities. Committed account-lock changes stay on `identity.account_locks`. The shared trail does not copy them. A lock refusal may use the shared trail. The first refusal test is delegated self-escalation on `principals.set-roles`, which returns the guard result before a write (`set-principal-roles-handler-application.cs` lines 56–61). The title `delegated_self_escalation` is `features/authorization/delegation-rules-contracts.cs` line 53.

**Integrity.** `REVOKE UPDATE, DELETE` does not stop the table owner, and `AddPostgres` creates no second login (`tw-tenancy`). The v1 control is a `BEFORE UPDATE OR DELETE` trigger that raises. That trigger is not a capture trigger. The in-memory port has no update or delete method. A hash chain stays deferred. Who would verify one stays an open owner question.

**Tenancy.** One table. A tenant policy must not be `organization_id IS NULL OR organization_id = setting`. That would show deployment-global role grants to every tenant. When row-level security arrives, the tenant role sees `organization_id = setting` only. `admin.audit.read` on the deployment is not that role. Null `organization_id` means deployment-global. Identity and roles stay deployment-global (`tw-tenancy`).

**Append-only on Postgres is the trigger above.** The template never prunes. Erasure of a stored reason, a tenant owner reading without `admin.audit.read`, and a named verifier stay open owner questions. The port accepts an allow-listed before/after shape and rejects unknown names. It does not scan values for strings that look like secrets. `reason` is the free-text field, and it is the erasure risk.

**In-memory.** A process counter and `TimeProvider` order the rows. They die with the process. `MemoryMergeBoundary` is a lock, not a rollback (`account-merger-application.cs`). The no-Postgres proof is that a write which throws before `Record` leaves no row, and that the port has no update or delete. It is not a claim that the in-memory role dictionary rolls back.

**Named SQL.** Unaudited by rule, because they are not the business history this trail is for: job claim, heartbeat, and completion; the ownership-guard `SELECT`; attachment byte updates. Not covered, and not blessed: `EfProfileStore.RemoveAsync` (`ExecuteDeleteAsync`, no transaction, `ef-profile-store-infrastructure.cs` lines 53–56), the directory snapshot upsert (`postgres-db-context-infrastructure.cs` lines 216–218), and the mail-preference insert. A new delete or replace of an audited target takes a transaction and inserts the audit row. Those three existing paths stay gaps until a later task. This task does not reserve that task.

**019.** Unblocked if it persists the current posting rule, replaces lines, and does not store `ReaEvent` rows aimed at that mutable aggregate. `RuleAmounts` (`financial-model.cs` line 154) reads the live lines. A delete foreign key does not freeze them. The immutable revision is Financial's, when Financial persists events.

**Citation notes kept out of the vote.** Job "no session" is `tw-background-jobs` line 25. The insert columns are `job-store-infrastructure.cs` lines 35–40. The missing-transaction throw is lines 29–33. Feedback from/to is `feedback-activity-domain.cs` lines 9–10. The actor comment is lines 13–15. Ownership triggers are `entity-type-configuration-emitter-tree.cs`, and they are not audit triggers.
