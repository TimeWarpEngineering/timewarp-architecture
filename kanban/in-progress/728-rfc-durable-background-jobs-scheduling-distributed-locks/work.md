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

## Results

### Review round 2

General review at effort 2 requested another fix pass. Of eight bugs, five are fixed (M2–M6), three are open (M1, M7, M8), and none were waived. No suggestions or nits. A surviving replica still needs a way to discover work after rollout, the delay calculation needs to handle unsupported or stale deadlines, and 728-001 must run before the schedule migration in 728-002. Both generated skill copies match the source. Reviewed the recorded gates without rerunning them. See `review/review-framework.md`, `review/round-2/merged.md`, and `review/round-2/verdict.json`.

### Review round 1

General review at effort 2 requested a fix pass. Six bugs were open (M1–M6). This pass updates the binding skill, Decisions 3, 4, and 5, and children 728-001, 728-002, and 728-004. See `review/round-1/merged.md`.

The durable job queue stays rows on the caller's Postgres transaction, with one worker in web-server and no idle poll. A failed job's `next_run_at` is in the worker delay and is recomputed after state changes and at startup, so a lone retry wakes with no later enqueue and no timer query. A process that starts after another replica exits loads that replica's pending deadline and lease expiry; an already-running process does not see the other process's later commits until a start reads them. A reclaim that would reach attempt 8 marks the row dead, clears ownership, and does not dispatch. Claim replay follows `PostgresSave.ExecuteAsync`: only a confirmed abort runs the claim again, and dispatch requires this worker's current ownership. Pending cancel and a leased cancel request are separate from worker-owned transitions. The heartbeat returns `cancel_requested`, and the first of completion or cancel to commit wins. The claim filter is `(type_name, payload_version)` pairs, so an older revision leaves a newer payload pending. Children 728-001 through 728-004 still carry the queue, schedules, the lock port, and the admin page. The directory lock integer and the replica counts are unchanged. Template smoke passed for SmokeDefault and SmokeNoPostgres, and the generated-skill inventory now requires `tw-background-jobs`.

### How to validate

- `./bin/dev build` — pass, 0 errors, 0 warnings, 170.5s, after the skill-inventory edit. Full log: `artifacts/dev-logs/build.log`.
- `./bin/dev lint-skills` — pass, 18 skills, including `tw-background-jobs` (2/2) and the two existing eval specs. This run is after the final skill sentence.
- `./bin/dev template-smoke` — pass, on the final skill text. SmokeDefault solution build 0 warnings, 0 errors, 33.66s; generated `dev build` passed; co-located runfiles 6/6, 5/5, and 4/4; Jaribu aggregators 718/718, 14/14, and 19/19. SmokeNoPostgres solution build 0 warnings, 0 errors, 47.12s, and stops after that build. Both generated apps report 18 `SKILL.md` files, including `tw-background-jobs`. Template smoke SUCCEEDED.
- `ganda repo audit --fix` — pass, 49 passed, 0 failed, 5 warnings (`build-settings`, `gitignore-scope`, `workflow-settings`, `written-paths`, and `kanban-landed` as Info for other live walks). `--fix` changed no file.
- No Jaribu file was added or edited. The C# edit adds `tw-background-jobs/SKILL.md` to `requiredSkillFiles` in `template-smoke-generated-content.cs`. No test file names `TemplateSmokeGeneratedContent`. `template-smoke` is the check, and it passed on this tree. `directory-sync-tests.cs` was not edited and has no `#if !JARIBU_MULTI` guard. This pass did not run it. CI runs it.

## Checklist additions

Parent `task.md` checklist is unchanged. The review's required tests are on the children:

- 728-001: lost-commit reply, mixed-version claim, crash-only exhaustion, one failed job retrying with no later enqueue and no query during the delay, pending cancel, and cancel racing success.
- 728-002: the delay keeps 728-001's pending deadline and lease expiry and adds the schedule instant.
- 728-004: pending cancel does not change a leased row, and a leased cancel request does not overwrite `succeeded` when completion commits first.

## Refactor proposal

None.

## Spec corrections

None. The six findings stay inside Decisions 3, 4, and 5. They do not change what this task delivers.

## Review

- Round 1: Changes requested — M1, M2, M3, M4, M5, M6. This fix pass addresses them. Round 2 requested fixes for M1, M7, and M8.
- Round 2: Blocked — open M1, M7, M8
