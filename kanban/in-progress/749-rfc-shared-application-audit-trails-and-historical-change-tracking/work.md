# Work

## Goal (implementer restatement)

- Decide what Architecture should supply to generated applications and what the application must own, using TimeWarp Financial as the first design case.
- A durable business audit trail must remain usable when diagnostic telemetry is sampled or expires.
- Read Financial 016 (domain model, including open PR #60) and 019 (posting-rule persistence) as requirements. Distinguish proposed work from shipped behavior.
- Walk through an agent changing a posting rule on behalf of a human, posting and reversing a journal entry without rewriting the original, and closing or locking a fiscal period.
- Show how an authorized reviewer reconstructs the sequence and identifies the rule version and source document.
- Include a rejected attempt, a rolled-back transaction and a retried background job.
- Reconcile Architecture 468 §2.6 item 4, 678, 114, 730, 737, 728 and 729. Verify actual implementations and gaps in identity, delegation, account locks, chat settings, EF persistence and generated apps.
- Include one non-financial example such as a role grant. Keep accounting rules in Financial.
- Decision 1 Capture: compare EF Core SaveChanges interceptors, PostgreSQL triggers, explicit application or domain events, event sourcing and hybrids, including tracked writes, bulk operations, raw SQL, background work and failed attempts.
- Decision 2 Consistency and history: append-only storage, tamper-evident options, reconstruction, transaction boundaries, ordering, retries, deduplication, failure behavior, corrections, and attempt versus committed change.
- Decision 3 Attribution: minimum event fields and their authoritative sources, including original actor, represented principal, delegation, tenant, action, target and version, UTC time, reason, outcome, correlation, and safe before/after values. Preserve historical IDs through merges.
- Decision 4 Access and lifecycle: permissions, tenant isolation, redaction, retention, deletion, integrity verification, and 468's permanent retention versus configurable application policy.
- Decision 5 Adoption: smallest reusable design, generators and template flags, PostgreSQL and no-Postgres behavior, migration of existing apps, a Financial pilot, what matters before Financial 019, and how to test it.
- Write `rfc/rfc.md`, collect independent ballots including one reviewer challenging the preferred design, tally, and fold accepted decisions into authoritative Architecture guidance on this task.
- Reserve implementation children only for concrete work. Leave runtime implementation, migrations and changes to Financial for subsequent tasks.

## Session

- Round 3 general review, Codex session 01a2d5a0-2c47-7380-8be7-93ff2c208675, effort 2, bound 120, harness uncapped. Read-only delta lookup by check_delta.

- Round 2 general review, Codex session 01a2d593-522c-7e33-8aa0-1bd5d07740dc, effort 2, bound 120, harness uncapped. Read-only child task lookup by trace.

- RFC oracle: Grok session 01a2d562-b35d-7ec3-a790-42b4fdd0e9cf (2027-01-02)
- Reviewer capture: 01a2d569-eb03-7110-b1a6-21683cc57884 (2027-01-02)
- Reviewer history: 01a2d569-eb03-7110-b1a6-21701ee77361 (2027-01-02)
- Reviewer adversarial: 01a2d569-eb03-7110-b1a6-21875585fb01 (2027-01-02)

- Round 1 general review, Codex session 01a2d582-9eec-7893-8e0f-08fab1ab68f3, effort 2, turn cap 120. Read-only source lookup by lookup.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts verdict.json — 2027-01-02T08:28:53Z
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d584-2a62-7a13-9598-0071cdf633de, max-turns 500, Done — 2027-01-02T08:43:40Z
- Implement oracle: implement-fix-3 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d594-86d3-7db0-a0ef-a21f52d3c312, max-turns 500, Done — 2027-01-02T08:58:03Z

## Review

- Round 3 closed M1 and M2. M3–M6 remain fixed.

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Fix pass 2: addressed M1–M6 in the resolution, `skills/tw-audit-trail/SKILL.md`, 749-001, 749-002, and 749-003. The review folder was not edited.
- Round 2: Blocked — open M1, M2
- Fix pass 3: addressed open M1 and M2 in the resolution, `skills/tw-audit-trail/SKILL.md`, 749-001, 749-002, and 749-003. The review folder was not edited.
- Round 3: Done
## Notes

The debate, the three ballots, the tally, and the maintainer resolution are in `rfc/rfc.md`. The rule is `skills/tw-audit-trail/SKILL.md`.

Reviewers: grok-reviewer-capture, grok-reviewer-history, and grok-reviewer-adversarial. The third was prompted to challenge the preferred design. All three chose E / A / A / A / A. The shared refinements were re-checked against the cited files and adopted in `rfc/rfc.md` under Resolution. Invariant 7 in the draft (no second save hook) was withdrawn. The adopted persistence decision is state-store EF, with the audit row added inside the existing `AggregateDbContext.SaveChanges` after the version bump, plus an explicit insert for SQL that bypasses the tracker.

Fold-in on this task:

- `skills/tw-audit-trail/SKILL.md` is the rule.
- `AGENTS.md` points at that skill and at 749-001, 749-002, and 749-003.
- `skills/tw-background-jobs/SKILL.md` says the job table is not the trail.
- `skills/tw-tenancy/SKILL.md` no longer says the queue does not exist. The enqueue copy is where the organization id lives.

Children, each with `Lands-with: 749`:

- 749-001 adds the port, the table, the raise trigger, and `admin.audit.read`.
- 749-002 records the four role and scope replaces. Depends on 749-001.
- 749-003 copies the resolved caller and the server correlation id onto the job payload at enqueue, and writes `jobs.schedules.id` onto the payload at scheduled dispatch. Depends on 749-001.

No Financial child. Accounting and the immutable posting-rule revision stay in Financial.

## Results

Three reviewers balloted the five decisions and all chose the author's letters: capture E (hybrid), consistency A (append-only pointers), attribution A (actor and subject always), access A (`admin.audit.read`, the template never prunes), and adoption A (smallest port, no new flag). The adopted refinements put the audit insert inside the save that already commits, after the tracker clear and the version bump. The row stores both principal ids from the resolved caller or from the enqueue copy, keeps ids at the time of the event, and stores before/after only for overwrites. A `BEFORE UPDATE OR DELETE` trigger raises, because the table owner is not stopped by `REVOKE`. Financial 019 may persist the current posting rule and must not point an event at that mutable aggregate. The rule is `skills/tw-audit-trail/SKILL.md`. The table, the four role and scope replaces, and the enqueue copy are 749-001, 749-002, and 749-003.

Review round 1 corrected six points in that rule. Commit order is the aggregate's `target_version`, or the latest committed replace when the write holds a lock until commit. `event_id` and PostgreSQL `now()` are not that order. `correlation_id` is required, and `causation_id` stays the job id or `jobs.schedules.id`. History, search, and export use `admin.audit.read`. As-of reconstruction also needs the domain read for each joined record, and a tenant sees only its own `organization_id`. Financial 019's check is that no persisted event references the mutable rule. The pilot, still in Financial, posts under revision A, replaces the current rule with B, and reconstructs and reverses using A and the source-document hash. Scheduled dispatch writes the schedule id into the payload. The smoke lookup finds the task folder by name.

Review round 2 corrected the two claims that round 1 left too strong. `TrySetRoleIdsAsync` holds `LOCK TABLE identity.principal_roles IN SHARE ROW EXCLUSIVE MODE` until commit, then a second valid writer can take that lock and commit. Both audit rows remain, and the second row's before ids are the first row's after ids. Aggregate concurrency rejects two writers that loaded the same original version. It does not reject every overlapping transaction. `correlation_id` is a server-minted id for one originating transaction, copied through enqueue and job retries. It is not `Activity.TraceId`. Two transactions that share a trace keep two ids, and each worker row stays linked to its own transaction after the job row is gone. The trace id stays on the span.

Rollout: this task lands the skill. 749-001 lands the port and the table. 749-002 and 749-003 follow that port. Financial 019 proceeds in its own repo without waiting on the table, and adds an immutable rule revision when it persists events.

Acceptance tests live on the children and in the skill: one transaction for the change and the row, a thrown save leaves no row, a `PostgresSave` lost reply leaves one row, a delegated role replace stores both principals and the old and new role ids with no `target_version`, two serialized role replaces of one principal both commit with consecutive before and after ids, a refused self-escalation does not change assignments, an unknown before/after name rolls back with the business write, a job retry after a committed effect does not write a second committed row, overlapping transactions on two aggregates that commit in reverse insert order, two aggregate writers on the same original version with one stale-write rollback, a request and its worker row sharing `correlation_id` after the job row is gone, two transactions on one trace keeping distinct correlations and linked worker rows, denied and cross-tenant reads, a scheduled dispatch whose causation is the schedule id, and `SmokeNoPostgres` builds.

Risks: the in-memory port dies with the process and `MemoryMergeBoundary` is a lock, so a no-Postgres test must not claim a rollback or a reverse commit. `EfProfileStore.RemoveAsync`, the directory snapshot upsert, and the mail-preference insert still have no trail and no child. A tenant policy of `organization_id IS NULL OR organization_id = setting` would leak deployment-global grants. Open owner questions, left open: who may shorten retention, how a stored reason meets an erasure demand without an update, whether a tenant owner can read without `admin.audit.read`, who would verify a later hash chain, and which Financial books actions require a reason. Inbound `traceparent` may set `Activity.Current`. The audit column does not copy that trace id.

### Review disposition

Round 3 of 3, general, effort 2. Clean disposition at `7e6d6f6693d281d72cfc1017be5f2a9f909f4fea`. Four bugs and two suggestions fixed, zero nits, zero open and zero waived. The RFC, skill and child checks now distinguish serialized role replacements from stale aggregate writes and keep worker effects linked to their originating transaction when two transactions share a trace. Reviewed the recorded build, skill lint, audit and smoke results without rerunning gates. Runtime tests belong to the children. See `review/review-framework.md`, `review/round-3/merged.md` and the host disposition in `review/round-3/verdict.json`.

Round 2, general, effort 2. Fix pass requested. Two bugs remain open (M1 and M2), two bugs are fixed (M3 and M4), and two suggestions are fixed (M5 and M6). No nits or waived findings. The role lock serializes successful replacements, and a trace can span multiple transactions. The acceptance criteria still need to distinguish serialization from a stale version conflict and transaction correlation from trace context. Reviewed the recorded build, skill lint, audit and smoke results without rerunning gates. See `review/review-framework.md`, `review/round-2/merged.md` and `review/round-2/verdict.json` for the host disposition.

Round 1, general, effort 2. Fix pass requested for four open bugs (M1–M4) and two open suggestions (M5–M6). No fixed or waived findings. The review covered ordering, correlation, read permissions, Financial acceptance criteria, schedule attribution and the smoke path. See `review/review-framework.md` and the host-rendered `review/round-1/merged.md` and `review/round-1/verdict.json`. Reviewed the recorded gates without rerunning them.

### How to validate

**Smoke**

```bash
test -f skills/tw-audit-trail/SKILL.md
rfc=$(find kanban -type f -path '*/749-rfc-shared-application-audit-trails-and-historical-change-tracking/rfc/rfc.md' -print -quit)
test -n "$rfc" && test -f "$rfc"
grep -F '**Host:**' "$rfc" | grep -v 'kanban/to-do'
for folder in 749-001-add-the-shared-audit-event-port-and-table 749-002-record-role-and-scope-replaces-on-the-audit-trail 749-003-copy-the-caller-onto-a-durable-job-at-enqueue; do
  task=$(find kanban -type f -path "*/${folder}/task.md" -print -quit)
  test -n "$task" && test -f "$task"
  grep -F 'Lands-with: 749' "$task"
done
grep -F '749-001' "$(find kanban -type f -path '*/749-002-record-role-and-scope-replaces-on-the-audit-trail/task.md' -print -quit)"
grep -F '749-001' "$(find kanban -type f -path '*/749-003-copy-the-caller-onto-a-durable-job-at-enqueue/task.md' -print -quit)"
grep -F 'It is not `Activity.Current.TraceId`' skills/tw-audit-trail/SKILL.md
grep -F 'same original version' skills/tw-audit-trail/SKILL.md
grep -F 'Two `TrySetRoleIdsAsync` replacements' skills/tw-audit-trail/SKILL.md
grep -F 'Two server transactions share one trace' skills/tw-audit-trail/SKILL.md
role=$(find kanban -type f -path '*/749-002-record-role-and-scope-replaces-on-the-audit-trail/task.md' -print -quit)
grep -F 'both commit' "$role"
if grep -F 'do not both commit' "$role"; then exit 1; fi
jobs=$(find kanban -type f -path '*/749-003-copy-the-caller-onto-a-durable-job-at-enqueue/task.md' -print -quit)
grep -F 'share one trace' "$jobs"
port=$(find kanban -type f -path '*/749-001-add-the-shared-audit-event-port-and-table/task.md' -print -quit)
grep -F 'same original version' "$port"
rfc=$(find kanban -type f -path '*/749-rfc-shared-application-audit-trails-and-historical-change-tracking/rfc/rfc.md' -print -quit)
grep -F 'Review round 2 corrects the source' "$rfc"
```

**Expect**

- `skills/tw-audit-trail/SKILL.md` names `audit.events`, `admin.audit.read`, the raise trigger, `correlation_id`, `target_version` as the aggregate order, and children 749-001, 749-002, and 749-003. The correlation source is a server mint per originating transaction. The skill says that id is not `Activity.Current.TraceId`.
- Two `TrySetRoleIdsAsync` replacements of one principal both commit, and the second before ids equal the first after ids. Two aggregate writers that load the same original version produce one commit and one stale-write rollback.
- Two server transactions that share one trace keep distinct `correlation_id` values, and each worker row shares only its originating transaction's id.
- `rfc/rfc.md` tally is 3–0 on E / A / A / A / A. Resolution records ordering, correlation, the four read operations, the 019 check, the Financial pilot, and scheduled dispatch. The Host line names the task folder and does not pin `kanban/to-do`. The correlation paragraph says review round 2 corrects the source.
- Each child `task.md` contains `Lands-with: 749`. 749-002 and 749-003 list `749-001` under Depends on. 749-001 has no Depends on heading. The find command still passes after a column move. 749-002 does not say overlapping replaces do not both commit.
- `AGENTS.md` has a Where-to-look row for `tw-audit-trail`.

**Automated gate**

- `./bin/dev build` — exit 0. `dev build: PASS 0 Error(s), 0 Warning(s) in 78.3s`. Full log: `artifacts/dev-logs/build.log`. The log records 0 Warning(s) and 0 Error(s) for each project it built.
- `./bin/dev lint-skills` — exit 0. Client-name scan passed. vally 0.19.0 linted 20 skills, 20 passed, including `tw-audit-trail`. Eval specs for `tw-architecture-start` and `tw-web-api-contracts` passed.
- `ganda repo audit --fix` — exit 0. 48 passed, 0 failed, 5 warnings. The warnings are build-settings, gitignore-scope, package-pin-currency (the latest TimeWarp.Mail release could not be resolved), workflow-settings, and written-paths (40 unmatched paths). `--fix` changed no file. Log: `artifacts/dev-logs/audit-fix-3.log`.

No product C# file changed, so there is no test file to pass to `./bin/dev test`. The smoke script above exited 0 (`SMOKE_OK`). The Host line names the task folder and does not contain a column path.

**Not in scope:** a running audit table, a migration, a Financial posting-rule revision, and tasks 730 and 737.

### Evidence boundaries

- **Proved:** none.
- **Trusted assumptions:** Financial task 016's model on the open PR branch, Financial task 019's card, and `gh pr view 60` showing that pull request open. If that branch changed after the read, the posting-rule line numbers in `rfc/rfc.md` can be stale. Architecture task kitchens 468, 678, 114, 728, 729, 730, and 737 were read as the board held them on 2027-01-02.
- **Empirical checks:** file reads of `TrySetRoleIdsAsync`, `LockRoleWritesAsync` (`SHARE ROW EXCLUSIVE MODE`), `SetRoleIdsUnderLockAsync`, and `AggregateVersionConvention`'s role in the skill. The location-independent smoke script exited 0. `./bin/dev build` passed with 0 errors and 0 warnings in 78.3s. `./bin/dev lint-skills` passed (20 skills). `ganda repo audit --fix` passed with 0 failed checks and changed no file.
- **Out of scope:** runtime behavior of `audit.events`, migrations, and changes in the Financial repository.


## Checklist additions

On 749-001: reverse-commit ordering, and denied, domain-withheld, and cross-tenant reads for history, search, as-of reconstruction, and export. `correlation_id` is a required column, minted once per originating transaction, and not copied from `Activity.TraceId`. Two writers that load the same original version produce one committed audit row and one stale-write rollback. A later writer that loads the committed version also commits.

On 749-002: `principals.set-roles` stays on `TrySetRoleIdsAsync`, whose table lock is held until commit. The before ids are the rows read under that lock. Two replacements of one principal both commit, and the second before ids equal the first after ids. As-of that principal is the latest committed replace.

On 749-003: server correlation copied at enqueue, request-to-worker correlation after the job row is deleted, and scheduled dispatch whose `causation_id` is `jobs.schedules.id` and not the new job id. Two transactions that share one trace keep distinct correlation ids, and each worker row stays linked to its own transaction.

## Refactor proposal

None.

## Spec corrections

None that change what task 749 delivers. Decision 3 already required correlation, and Decision 2 already required an order of committed effects. Review round 2 corrected how those are tested.

Original, 749-002 checklist: "Overlapping replaces of that principal do not both commit."
Change: two `TrySetRoleIdsAsync` replacements of one principal both commit. The second waits on the table lock, and its before ids equal the first row's after ids.

Original, 749-001 checklist: "A transaction that overlaps a committed write of the same aggregate raises `DbUpdateConcurrencyException` and leaves no audit row."
Change: two writers that load the same original version produce one commit and one stale-write rollback. A later writer that loads the version already committed also commits.

Original, skill and resolution: `correlation_id` copies `Activity.Current.TraceId`, or mints an `ActivityTraceId` when that activity is null.
Change: the server mints one id per originating transaction, copies it through enqueue and job retries, and leaves the trace id on the span. Two transactions that share a trace keep two ids.

## Learnings

Round 1 identified a misread in the Decision 4 restatement. It condensed the access requirement to “permissions” and the guidance addressed general read and export without saying how search and as-of reconstruction are authorized. Keep all four operations explicit, including access to the domain records used in reconstruction.

`event_id` and `now()` looked like an order and are not one. Identity is allocated at insert. `now()` is transaction start. Two open transactions can commit in the other direction. The supported order is `target_version` on one aggregate, or the latest committed replace when the write holds its lock until commit.

A lock held until commit serializes the writers who take it. The second writer can still commit after the first. Optimistic concurrency is the other case: two writers of one version, and the stale write rolls back. Decision 3's correlation requirement was initially misread as trace correlation. A trace ID identifies a distributed trace that can contain multiple spans and server transactions. Each originating transaction needs its own audit correlation ID so its worker effects remain identifiable after job retention removes the job row.
