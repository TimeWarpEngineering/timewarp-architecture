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

- RFC oracle: Grok session 01a2d562-b35d-7ec3-a790-42b4fdd0e9cf (2027-01-02)
- Reviewer capture: 01a2d569-eb03-7110-b1a6-21683cc57884 (2027-01-02)
- Reviewer history: 01a2d569-eb03-7110-b1a6-21701ee77361 (2027-01-02)
- Reviewer adversarial: 01a2d569-eb03-7110-b1a6-21875585fb01 (2027-01-02)

- Round 1 general review, Codex session 01a2d582-9eec-7893-8e0f-08fab1ab68f3, effort 2, turn cap 120. Read-only source lookup by lookup.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts verdict.json — 2027-01-02T08:28:53Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6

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
- 749-003 copies the resolved caller onto the job payload at enqueue. Depends on 749-001.

No Financial child. Accounting and the immutable posting-rule revision stay in Financial.

## Results

Three reviewers balloted the five decisions and all chose the author's letters: capture E (hybrid), consistency A (append-only pointers), attribution A (actor and subject always), access A (`admin.audit.read`, the template never prunes), and adoption A (smallest port, no new flag). The adopted refinements put the audit insert inside the save that already commits, after the tracker clear and the version bump. The row stores both principal ids from the resolved caller or from the enqueue copy, keeps ids at the time of the event, and stores before/after only for overwrites. A `BEFORE UPDATE OR DELETE` trigger raises, because the table owner is not stopped by `REVOKE`. Financial 019 may persist the current posting rule and must not point an event at that mutable aggregate. The rule is `skills/tw-audit-trail/SKILL.md`. The table, the four role and scope replaces, and the enqueue copy are 749-001, 749-002, and 749-003.

Rollout: this task lands the skill. 749-001 lands the port and the table. 749-002 and 749-003 follow that port. Financial 019 proceeds in its own repo without waiting on the table, and adds an immutable rule revision when it persists events.

Acceptance tests live on the children and in the skill: one transaction for the change and the row, a thrown save leaves no row, a `PostgresSave` lost reply leaves one row, a delegated role replace stores both principals and the old and new role ids with no `target_version`, a refused self-escalation does not change assignments, an unknown before/after name rolls back with the business write, a job retry after a committed effect does not write a second committed row, and `SmokeNoPostgres` builds.

Risks: the in-memory port dies with the process and `MemoryMergeBoundary` is a lock, so a no-Postgres test must not claim a rollback. `EfProfileStore.RemoveAsync`, the directory snapshot upsert, and the mail-preference insert still have no trail and no child. A tenant policy of `organization_id IS NULL OR organization_id = setting` would leak deployment-global grants. Open owner questions, left open: who may shorten retention, how a stored reason meets an erasure demand without an update, whether a tenant owner can read without `admin.audit.read`, who would verify a later hash chain, and which Financial books actions require a reason.

### Review disposition

Round 1, general, effort 2. Fix pass requested for four open bugs (M1–M4) and two open suggestions (M5–M6). No fixed or waived findings. The review covered ordering, correlation, read permissions, Financial acceptance criteria, schedule attribution and the smoke path. See `review/review-framework.md` and the host-rendered `review/round-1/merged.md` and `review/round-1/verdict.json`. Reviewed the recorded gates without rerunning them.

### How to validate

**Smoke**

```bash
test -f skills/tw-audit-trail/SKILL.md
test -f kanban/to-do/749-rfc-shared-application-audit-trails-and-historical-change-tracking/rfc/rfc.md
grep -n 'Lands-with: 749' kanban/to-do/749-001-add-the-shared-audit-event-port-and-table/task.md kanban/to-do/749-002-record-role-and-scope-replaces-on-the-audit-trail/task.md kanban/to-do/749-003-copy-the-caller-onto-a-durable-job-at-enqueue/task.md
grep -n '749-001' kanban/to-do/749-002-record-role-and-scope-replaces-on-the-audit-trail/task.md kanban/to-do/749-003-copy-the-caller-onto-a-durable-job-at-enqueue/task.md
```

**Expect**

- `skills/tw-audit-trail/SKILL.md` names `audit.events`, `admin.audit.read`, the raise trigger, and children 749-001, 749-002, and 749-003.
- `rfc/rfc.md` tally is 3–0 on E / A / A / A / A, and Resolution records the refinements.
- Each child `task.md` contains `Lands-with: 749`. 749-002 and 749-003 list `749-001` under Depends on. 749-001 has no Depends on heading.
- `AGENTS.md` has a Where-to-look row for `tw-audit-trail`.

**Automated gate**

- `./bin/dev lint-skills` — exit 0. Client-name scan passed. vally 0.19.0 linted 20 skills, 20 passed, including `tw-audit-trail`. Eval specs for `tw-architecture-start` and `tw-web-api-contracts` passed.
- `./bin/dev build` — exit 0. `dev build: PASS 0 Error(s), 0 Warning(s) in 385.0s`. Full log: `artifacts/dev-logs/build.log`.
- `ganda repo audit --fix` — exit 0. 47 passed, 0 failed, 6 warnings. The warnings are the existing build-settings, gitignore-scope, package-pin-currency, workflow-settings, and written-paths checks, plus an info line for task 736-004. `--fix` changed no file.

No product C# file changed, so there is no test file to pass to `./bin/dev test`.

**Not in scope:** a running audit table, a migration, a Financial posting-rule revision, and tasks 730 and 737.

### Evidence boundaries

- **Proved:** none.
- **Trusted assumptions:** Financial task 016's model on the open PR branch, Financial task 019's card, and `gh pr view 60` showing that pull request open. If that branch changed after the read, the posting-rule line numbers in `rfc/rfc.md` can be stale. Architecture task kitchens 468, 678, 114, 728, 729, 730, and 737 were read as the board held them on 2027-01-02.
- **Empirical checks:** file reads of the principal accessor, the role store, `PostgresSave`, `AggregateDbContext.SaveChanges`, the job enqueue insert, the tenancy skill, and the Financial model on the 016 branch. `./bin/dev lint-skills` passed (20 skills). `./bin/dev build` passed with 0 errors and 0 warnings. `ganda repo audit --fix` passed with 0 failed checks and changed no file.
- **Out of scope:** runtime behavior of `audit.events`, migrations, and changes in the Financial repository.


## Learnings

Round 1 identified a misread in the Decision 4 restatement. It condensed the access requirement to “permissions” and the guidance addressed general read and export without saying how search and as-of reconstruction are authorized. Keep all four operations explicit, including access to the domain records used in reconstruction.
