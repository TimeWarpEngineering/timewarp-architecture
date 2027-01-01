# Work — 728 RFC: Durable background jobs, scheduling, and distributed locks

## Goal (implementer restatement)

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 728 --routine rfc`).
- Ground an evidence matrix in `source/container-apps/web/platform/postgres/`, `source/container-apps/aspire/`, `Directory.Packages.props`, `.template.config/template.json`, and `skills/tw-deploy/`.
- Separate objective invariants (transactional enqueue atomicity with `PostgresDbContext`, Neon pooler safety, `SmokeNoPostgres` clean build/test, task `676` manual-only M365 sync preserved) from Decisions 1–5.
- Present first-principles options, trade-offs, and an author lean for each decision.
- Collect independent ballots from different models, including one adversarial review. Record each model and session under `## Reviewer opinions`, re-verify falsifiable PostgreSQL/Npgsql/pooler claims, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 728 --title "..."` with `Lands-with: 728` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Session

- RFC oracle: Grok 4.7 (2027-01-01)
- Architecture ballot: Grok 4.7, subagent 01a2d120-d51a-7420-8175-3704f1413519. The ballot text says session unknown.
- Operations ballot: claude-opus-5-6, `ganda advisor consult --harness claude --effort high`. No session id in the advisor output.
- Adversarial ballot: gpt-6.3-astra, Codex session 01a2d121-b5f4-7613-b719-2bbca531a296, Codex v0.180.0, reasoning effort none.
- Round 1 general review, effort 2, Codex session 01a2d136-fda8-7eb1-b830-51bf460e631e, turn cap 120 (harness uncapped). Read-only source lookup by gpt-6-luna.
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts verdict.json — 2027-01-01T12:27:38Z
- Fix pass implement-fix-2: Grok 4.7 (2027-01-01). Addresses review round 1 M1–M6.
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d138-5bb3-7140-b201-e448aff1f56f, max-turns 500, Done — 2027-01-01T13:25:54Z
- Round 2 general review, effort 2, Codex session 01a2d16e-d7e8-71e2-b146-44edb82a9bba, bound 120 (harness uncapped). Read-only cross-check by gpt-6-luna.
- Fix pass implement-fix-3: Grok 4.7 (2027-01-01). Addresses review round 2 M1, M7, and M8.
- Implement oracle: implement-fix-3 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d170-0202-7ba1-ac08-f34f01fc2efa, max-turns 500, Done — 2027-01-01T14:07:45Z
- Round 3 general review, effort 2, Codex session 01a2d196-2a41-7121-a90c-c4ef6461977e, bound 120 (harness uncapped). Read-only task and validation cross-check by gpt-6.2-sol.

## Results

Round 3 disposition — changes requested. General review at effort 2 found 8 fixed bugs (M1–M8) and 1 open bug (M9), with no suggestions, nits, or exceptions. The goal matches the original task. Reviewed the recorded gates without rerunning them. See `review/review-framework.md` and the host's `review/round-3/merged.md` and `review/round-3/verdict.json`.

Review round 2 left M1, M7, and M8 open. This pass closes them in the binding skill, Decision 4, invariant 8, and children 728-001 and 728-002. Round 1's M2–M6 stay closed. The startup-only snapshot from the previous pass is replaced: a running worker discovers another replica's commit on a 15-minute read.

The durable job queue stays rows on the caller's Postgres transaction, with one worker in web-server. A running worker loads other replicas' commits with one discovery read every 15 minutes, including when its eligible set is empty, so a survivor that started before another replica committed a retry or a lease still runs that work after the writer exits. A deadline this process already loaded that is sooner than that read wakes with no query in between. Neon still suspends, because the gap is longer than 5 minutes. Minima use supported type-and-version pairs only. A claim that returns nothing replaces a past deadline instead of spinning. Child 728-001 reads pending and lease deadlines only and proves that on a database with no jobs.schedules table. Child 728-002 adds the schedule instant after that migration. Claim replay, cancellation, mixed-version claims, and crash-only exhaustion stay as the previous pass specified.

### How to validate

- `./bin/dev build` — pass, 0 errors, 0 warnings, 130.1s. Full log: `artifacts/dev-logs/build.log`. The C# edit is the `AcaNeonCompute` Design comment, and this build is after that edit. Later edits are markdown.
- No Jaribu file was added or edited. No test file names `AcaNeonCompute`. The comment does not change behavior. CI runs the suite.
- `./bin/dev lint-skills` — pass on the final skill text. vally 0.19.0, 18 skills, `tw-background-jobs` 2/2.
- `./bin/dev template-smoke` — pass on the final skill text. SmokeDefault solution build 0 warnings, 0 errors, 29.36s; generated `dev build` passed; co-located runfiles 6/6, 5/5, and 4/4; Jaribu aggregators 718/718, 14/14, and 19/19. SmokeNoPostgres solution build 0 warnings, 0 errors, 23.62s, and stops after that build. Both generated apps report 18 `SKILL.md` files. `diff -q` of each generated `skills/tw-background-jobs/SKILL.md` against the source matched. Template smoke SUCCEEDED.
- `ganda repo audit --fix` — pass, 49 passed, 0 failed, 5 warnings (`build-settings`, `gitignore-scope`, `workflow-settings`, `written-paths`, and `kanban-landed` as Info for other live walks). `--fix` changed no file.
- Smoke: a generated app ships `tw-background-jobs` matching this source, 18 skills, `analysis/` excluded.
- Expect: child 728-001, driven by `TimeProvider`, runs a failed job whose `next_run_at` sits inside the discovery gap with no job-table query during that delay; the same survivor process loads a retry or a lease the writer commits after the survivor's startup read and then exits; an overdue unsupported pending job plus a later supported retry does not spin, and the supported handler runs; the queue-only startup and discovery reads name `jobs.jobs` only and pass with no `jobs.schedules` table. Child 728-002, after the schedule migration, delays until a not-paused schedule instant.

## Checklist additions

Parent `task.md` checklist is unchanged. The required tests are on the children:

- 728-001: lost-commit reply, mixed-version claim, crash-only exhaustion, one failed job inside the discovery gap with no later enqueue and no query during that delay, the two-replica discovery read after the writer exits, the overdue unsupported job beside a later supported retry, the queue-only startup test with no `jobs.schedules` table, pending cancel, and cancel racing success.
- 728-002: the delay keeps 728-001's eligible pending deadline, eligible lease expiry, and 15-minute discovery read, and adds the earliest not-paused schedule instant after the schedule migration. A test shows the worker delays until that instant.
- 728-004: pending cancel does not change a leased row, and a leased cancel request does not overwrite `succeeded` when completion commits first.

## Refactor proposal

None.

## Spec corrections

The goal is unchanged: do not keep Neon awake, and do not poll on an interval of 5 minutes or less.

- Original invariant 8: "No timer query against Postgres while the queue is empty." Changed to: do not query on an interval of 5 minutes or less while no eligible deadline is sooner, and while the process is running take one discovery read every 15 minutes, including when the eligible set is empty. A loaded deadline that is sooner still wakes with no query in between.
- Original 728-001 delay-set line: "The delay set is the earliest pending `next_run_at`, the earliest `lease_until`, and the earliest schedule instant this process has written or loaded." Changed to the two eligible job minima plus the 15-minute discovery instant. The schedule instant moves to 728-002, which depends on 728-001 and creates `jobs.schedules`.

## Review

- Round 1: Changes requested — M1, M2, M3, M4, M5, M6. The implement-fix-2 pass addressed them.
- Round 2: Changes requested — M1, M7, M8. This pass addresses them. M2–M6 stay closed.
- Round 3 — M1, M7 and M8 are fixed. M9 remains open. If another replica cancels the last pending job before the local claim, the empty-claim rule at `skills/tw-background-jobs/SKILL.md:135` sends the worker to discovery even when a known schedule is due sooner. Preserve the schedule in the replacement set after 728-002, align Decision 4, and cover this race in 728-002.
- Round 3: Blocked — open M9
