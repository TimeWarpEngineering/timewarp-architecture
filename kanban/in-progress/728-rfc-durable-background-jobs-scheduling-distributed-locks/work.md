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

## Results

### Review round 1

General review at effort 2 requests a fix pass on task 728. Six bugs remain open (M1–M6), with no suggestions, nits, fixes, or exceptions. The binding guidance needs corrections for retry wakeups, exhausted leases, ambiguous commits, operator cancellation, and payload versions. The validation record lacks generated-template smoke coverage. The original task and implementer restatement agree. Reviewed the recorded gates without rerunning them. See `review/review-framework.md`, `review/round-1/merged.md`, and `review/round-1/verdict.json`.

### Implementation

The ballot is 3–0 for a first-party Postgres queue (A), a hybrid lock (D) whose directory key stays `7831286459201`, and a mediator worker request (B) with a claim token. Topology is "A, signal and delay": the worker lives in web-server, wakes on an in-process signal and a delay until a known deadline, and does not poll Postgres while idle. Missed runs default to one catch-up. Packaging stays `#if postgres` with no new template symbol. The page will use `admin.jobs.read` and `admin.jobs.manage`, not `admin.access`. Codex's external kicker is not adopted. The TickerQ pooler sentence is migrations-only and is not treated as a runtime ban.

Fold-in on this task is `skills/tw-background-jobs` (the rule), Design notes on `PostgresDbContext` and `AcaNeonCompute`, the scale-to-zero paragraph in `skills/tw-deploy/references/azure-container-apps-neon.md`, and the job-row note in `skills/tw-aggregate-pattern`. The lock integer and the replica counts are unchanged. The queue, the schedules, the lock port, and the admin page are children 728-001 through 728-004, each `Lands-with: 728`. 728-002 depends on 728-001. 728-004 depends on 728-001 and 728-002.

Deferred, with no kitchen: a dedicated worker host, a broker, automating task 676, a catch-up storm, a job-library adoption, seconds-level cron, a queue-depth gauge, an external HTTP kicker, and the `IEmailOutbox` implementation (task 726 owns that port and must enqueue here).

### How to validate

- `./bin/dev build` — pass, 0 errors, 0 warnings, 238.0s, after the audit version bump. The first build failed TWA0054 on a parenthesized lock integer in a Design comment; the comment now points at the statement instead of repeating the integer. Full log: `artifacts/dev-logs/build.log`.
- `./bin/dev lint-skills` — pass, 18 skills, including `tw-background-jobs` (2/2) and the two existing eval specs. The first lint failed `valid-refs` on a cross-skill relative link; the skill now names the path as text.
- `ganda repo audit --fix` — pass, 50 passed, 0 failed, 4 warnings (`build-settings`, `gitignore-scope`, `workflow-settings`, `written-paths`). `--fix` raised `<Version>` in `source/Directory.Build.props` from `2.0.0-beta.55` to `2.0.0-beta.56`.
- No test file was added or edited. The C# edits are Design-region comments. `RunDirectoryAsync` still locks `7831286459201`, and `AcaNeonCompute.MinReplicas` is still 0. Covering tests `tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs` have no `#if !JARIBU_MULTI` guard, so they are not a standalone runfile. CI runs them.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
