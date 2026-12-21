# Work: task 643

## Goal (implementer restatement)

- Move this repository's TimeWarp tool config and Ganda audit baselines from `.timewarp/` to `.tools/timewarp/`, following the TimeWarp tooling path migration specification, revision 2 (timewarp-flow blob `cfcfe8af0b830cce7e33a44af5bdc19ac3c87198`).
- Follow its Procedure: save the pinned `tools-timewarp-path-migration.sh` (blob `0e503cd45e4fc1e161820052f57c73676cb2a9af`) outside the checkout, run pre-checks P1 to P9, `ttp plan`, `ttp apply`, `ttp refs` and `ttp triggers` with only the Allowed updates edits, one commit, then post-checks Q1 to Q9; record Q10 (host) and Q11 (after merge) by kind.
- Move only the six mapped files, with unchanged bytes and mode. Change no key, value, or baseline entry.
- Leave Git hooks, `core.hooksPath`, every other `.timewarp/` file, the flat pilot paths, and every path ADR-0015 keeps where they are.
- On a `divergent`, `unreadable`, or `flat-pilot` row, a stopping `paths-ignore` filter, a failed pre-check, or a stopping match under Allowed updates, change nothing and end Blocked naming each path.
- When every row is `missing` or `migrated`, record `No product change: already current under repo change spec tools-timewarp-paths`.
- No package bump and no release.
- Under `## Results`, write a `### Migration evidence` section: the plan lines, then one line per check id with its kind (ran, source review, host, after merge) and its result.

## Results

Moved this repository's three tracked TimeWarp tool files from `.timewarp/` to the canonical `.tools/timewarp/` paths, following repo change spec tools-timewarp-paths revision 2. `ttp apply` moved `.timewarp/dev.jsonc` to `.tools/timewarp/dev-cli/dev.jsonc`, and `.timewarp/suppression-baseline.json` and `.timewarp/line-cap-baseline.json` to `.tools/timewarp/ganda/audit/`. Each move keeps its bytes and mode (100% renames). The same commit updates three lines of prose to the moved paths: `documentation/developer/guides/releasing.md`, a Design comment in `create-role-tests.cs`, and the header comment in `workflow-path-classes-tests.cs`. No key, value, baseline entry, workflow filter, `.gitignore` entry, hook, or other `.timewarp/` file changed. No package bump and no release. The first pass stopped at P9 because two readers used the legacy path. Task 644 (PR #871) fixed both: they now read the canonical path first and fall back to `.timewarp/`. This resume merged master and ran the whole procedure again from P1.

### Migration evidence

Spec: tools-timewarp-paths revision 2, sha256 1f9d7f453f3db99d3a0913feef6f1dd1ca35f7bbe73192802b8f5ae5082f5161 (page blob cfcfe8af0b830cce7e33a44af5bdc19ac3c87198, procedure blob 0e503cd45e4fc1e161820052f57c73676cb2a9af)
Plan:
plan .timewarp/dev.jsonc -> .tools/timewarp/dev-cli/dev.jsonc: legacy-only => move
plan .timewarp/ganda.jsonc -> .tools/timewarp/ganda/ganda.jsonc: missing => none
plan .timewarp/suppression-baseline.json -> .tools/timewarp/ganda/audit/suppression-baseline.json: legacy-only => move
plan .timewarp/line-cap-baseline.json -> .tools/timewarp/ganda/audit/line-cap-baseline.json: legacy-only => move
plan .timewarp/source-comments-baseline.json -> .tools/timewarp/ganda/audit/source-comments-baseline.json: missing => none
plan .timewarp/region-annotations-baseline.json -> .tools/timewarp/ganda/audit/region-annotations-baseline.json: missing => none
`ttp apply`: exit 0, `result: moved 3, removed 0 identical legacy copies`.
Checks:
- P1 ran: ganda 1.0.0-beta.40+22ec1a3cceac32d267826486346bf9ffc28bad68; `merge-base --is-ancestor 23859d8d 22ec1a3c` exit 0
- P2 ran: `Directory.Packages.props:33` pins TimeWarp.Nuru.DevCli 4.0.0-beta.26 (pass)
- P3 ran: origin/HEAD 95434d6c4 tracks `.timewarp/dev.jsonc` 100644 9b0bf9a10d107b7f6d98a182de56956f5783ae69, `.timewarp/line-cap-baseline.json` 100644 11a5ba33e192b986c338d379804dc83e0a03a29b, `.timewarp/suppression-baseline.json` 100644 fc260bff35b2c97eda10df5e7ea2fd539cff4a42; nothing under `.tools/`
- P4 n/a: no `ganda.jsonc` tracked
- P5 ran: `ttp classify` from a scratch detached worktree at 0873a258e, from `.` and `source/`, with no conflict warning and no `could not be read`. PR `.github/actions/setup-ci/probe.txt` (buildPaths): build. PR `timewarp-templates/probe.md` (buildPaths; markdown, so it builds only when dev.jsonc is read): build. PR `skills/tw-csharp/probe.md`: skip. PR `skills/tw-csharp/probe.txt` (nonBuildPaths; non-markdown, so it skips only when dev.jsonc is read): skip. PR `kanban/probe.md`: skip. Push `kanban/probe.md`: build
- P6 ran: `ganda repo audit --verbose` exit 0; analyzer-suppressions PASS (771, none above the baseline); source-file-line-cap PASS; source-comments SKIP (off); region-annotations PASS; vscode-window-icon FAIL (Warning, unrelated; local VS Code state)
- P7 ran: `ttp refs` matched `.github/app-workflows/workflow.yml:47-48`, `documentation/developer/guides/releasing.md:79`, `readme.md:62`, `create-role-tests.cs:15`, `app-ci-workflow-shape-tests.cs:26-27`, `workflow-path-classes-tests.cs:9,89-90,393-394`, `timewarp-architecture-template.csproj:43`, `template-smoke-dev-cli.cs:10,34,84,86`, `workflow-path-classes.cs:114`
- P8 ran: `ttp triggers` exit 0. In `.github/workflows/workflow.yml`, pull_request runs for every legacy path (no-filter). Push skips every legacy and every canonical path (paths filter). No `=> needs` and no `=> stop` line
- P9 source review: no stopping match. Replaced as prose or comments: `releasing.md:79`, `create-role-tests.cs:15`, `workflow-path-classes-tests.cs:9`. No edit: `.tools/` text in `app-workflows/workflow.yml`, `readme.md`, the csproj comment, `template-smoke-dev-cli.cs:10,34` and the tests. No edit, already canonical with a legacy fallback (task 644): readers `timewarp-architecture-template.csproj:20-21` (`DevConfigPath`) and `workflow-path-classes-tests.cs:213-214`. No edit: `workflow-path-classes.cs:114`, `workflow-path-classes-tests.cs:89-90,393-394` and `template-smoke-dev-cli.cs:84,86` name both paths on purpose (fast-only classifier list, and a check that a generated app has no legacy copy); `app-ci-workflow-shape-tests.cs:27` asserts the generated app's `.timewarp/**` filter, which the spec keeps. A wider search (`.timewarp[\\"/]`, `"\.timewarp"`) found nothing else besides `.gitignore:513` (`/.timewarp/signals/`, not mapped). dev.jsonc has no entry naming `.tools` or `.timewarp`. No `ganda.jsonc`, so no `worktree.onCreate`
- Q1 ran: `ttp check` exit 0, `check: pass`; each of the three canonical files keeps mode 100644 and its P3 blob
- Q2 ran: `git diff -M --stat origin/HEAD...HEAD` (outside `kanban/`) shows three renames at 100% plus the three one-line prose edits, nothing else
- Q3 n/a: no `ganda.jsonc`
- Q4 ran: the P5 probes on migration commit 92961d510, in a scratch detached worktree (removed afterwards), from `.` and `source/`. Every decision equals P5, with no conflict warning
- Q5 ran: Q4 in the claimed worktree itself (a linked worktree: `--git-dir` is `timewarp-architecture.git/worktrees/task-643-…`, `--git-common-dir` is `timewarp-architecture.git`), at task HEAD 199d4428b with a clean tree, `.timewarp/` empty on disk and `.tools/timewarp/dev-cli/dev.jsonc` present. `ttp classify 199d4428b <probe> <subdir> <event>` with `DEV=<claimed worktree>/bin/dev`, run from the claimed worktree root (`.`) and from `source/`. Probe commits were made on base 199d4428b in a scratch detached worktree, never on the task branch; the scratch worktree was removed afterwards: setup-ci 5ef20b8b, templates 55a69007, skill md 1a4a54c5, skill txt b5d45a61, kanban 1b3b12b2, line-cap baseline f90fad63. Decisions, the same from `.` and `source/`: PR `.github/actions/setup-ci/probe.txt`: build. PR `timewarp-templates/probe.md`: build. PR `skills/tw-csharp/probe.md`: skip. PR `skills/tw-csharp/probe.txt`: skip. PR `kanban/probe.md`: skip. Push `kanban/probe.md`: build. PR `.tools/timewarp/ganda/audit/line-cap-baseline.json`: build (`Build path changed: .tools/timewarp/ganda/audit/line-cap-baseline.json`). Every decision equals P5 and Q4; no `exist and differ` conflict warning and no `could not be read` in any of the 14 runs. Q3 in a clean clone: n/a, no `ganda.jsonc` is tracked (Q3 n/a)
- Q6 ran: `ganda repo audit --verbose` exit 0, with the same P6 results (analyzer-suppressions 771, none above the baseline; source-file-line-cap PASS; source-comments SKIP; region-annotations PASS). vscode-window-icon now PASS (local state). Ratchet probes, reverted afterwards with a clean `git status`: `#pragma warning disable CA1822` appended to `create-role-tests.cs` made analyzer-suppressions FAIL, naming `.tools/timewarp/ganda/audit/suppression-baseline.json`; `contract-conventions-rfc.md` grown to 558 lines made source-file-line-cap FAIL (`558 lines, baseline 553`)
- Q7 ran: `ttp classify 0873a258e a1a4492c8` (a commit holding only the `ttp apply` result): pull_request `Build path changed: .timewarp/dev.jsonc. Full build.` gives `decision: build`; push gives `decision: build`. From migration commit 92961d510 to a probe changing only `.tools/timewarp/ganda/audit/line-cap-baseline.json`, as pull_request, from `.` and `source/`: `Build path changed: .tools/timewarp/ganda/audit/line-cap-baseline.json. Full build.` gives `decision: build`
- Q8 ran: `ttp triggers` exit 0, with no `=>` line. pull_request runs for every canonical path, as P8 ran for the legacy paths. Push skips both, as in P8. Every legacy decision equals P8
- Q9 n/a: no `ganda.jsonc`, so no `worktree.onCreate`
- Q10 host: see the walk's audit and attest step and the pull request's required checks
- Q11 after merge: Flow 273. P8 and Q8 show that `workflow.yml` push skips the moved paths (paths filter), so no push workflow is expected to start for the moved files alone

### Gates

- `./bin/dev build`: PASS, 0 Error(s), 0 Warning(s)
- `./bin/dev test tests/tools/dev-cli-tests/workflow-path-classes-tests.cs`: PASS (7 classes, including `Classify_Given_.RepoBuildConfig_Should_SkipSkillPathsAndBuildTheSetupAction`, which now reads the canonical `dev.jsonc`)
- `./bin/dev test source/container-apps/web/features/admin/roles/create-role/create-role-tests.cs`: PASS (same `dev test` call; 8 passed, 0 failed)
- `ganda repo audit --fix`: exit 0, with no file changed
- Fix pass 2 (review round 1 M1): reran Q4 from the claimed worktree root and `source/` and recorded it under Q5. Kanban-only change, so no build or test rerun. `ganda repo audit --fix`: exit 0, 47 passed, 0 failed, 0 warnings, no file changed
- Fix pass (verify: kitchen missing `## Results`): the goal's last bullet had swallowed the `## Results` heading. Completed the bullet and restored the heading. Kanban-only change, so no build or test rerun. `ganda repo audit --fix`: exit 0, 47 passed, 0 failed, no file changed

### How to validate

Smoke: `git ls-tree -r HEAD -- .timewarp .tools`, then `bash -c 'source /tmp/ttp.sh && ttp check'` with the procedure blob 0e503cd45e4fc1e161820052f57c73676cb2a9af saved to `/tmp/ttp.sh`
Expect: only `.tools/timewarp/dev-cli/dev.jsonc`, `.tools/timewarp/ganda/audit/line-cap-baseline.json` and `.tools/timewarp/ganda/audit/suppression-baseline.json`, with blobs 9b0bf9a1, 11a5ba33 and fc260bff. `ttp check` prints `check: pass`.
Smoke: `ganda repo audit --verbose` and `./bin/dev test tests/tools/dev-cli-tests/workflow-path-classes-tests.cs`
Expect: analyzer-suppressions PASS with 771, none above the baseline (read from the canonical baseline); the test passes after reading `.tools/timewarp/dev-cli/dev.jsonc`.

### Review disposition

Round 1 (general, effort 1) requests a fix pass for M1. One bug is open, with no suggestions, nits, fixed findings or exceptions. The three moves preserve the original blobs and modes. Q5 records only the scratch worktree. Repeat the classification checks from the claimed worktree root and `source/` and record the results. See `review/review-framework.md`, `review/round-1/merged.md` and `review/round-1/verdict.json`.

Round 2 (general, effort 1) closes M1. Final disposition is clean after two rounds, with one fixed bug, no open findings, no suggestions or nits and no exceptions. Q5 records matching decisions from the claim root and `source/` across 14 runs without conflict or read warnings. See `review/review-framework.md`, `review/round-2/merged.md` and `review/round-2/verdict.json`.

## Session

- Round 2 general reviewer, Codex session 01a2984e-9ea9-7120-b887-82a4c3cf6df4, effort 1, uncapped. The scope helper checked the changed files.

- Round 1 general reviewer, Codex session 01a2984b-37c5-7040-9741-30420f91f595, effort 1, uncapped. The references helper checked consumers and packaging.

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1f5d28ff-19b9-43b3-9beb-432535f2d57d, max-turns 500, Blocked — 2026-12-21T08:44:54Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 7342a48f-96bc-4d94-b481-5143e7ed12dc, max-turns 500, Done — 2026-12-21T11:06:43Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9eb65168-f8dd-430a-94fd-27e068897c82, max-turns 500, Done — 2026-12-21T11:08:59Z
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 80), artifacts verdict.json — 2026-12-21T11:10:57Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 507391b6-020e-4186-8c4b-1c7f8f543085, max-turns 500, Done — 2026-12-21T11:12:41Z

## Blocked

- Resolved 2026-12-21: task 644 (PR #871) moved both readers to the canonical path with a legacy fallback. The walk resumed and finished the migration.

2026-12-21: Two places must stop reading the old `.timewarp/dev.jsonc` path before the move: the template csproj build item `<Content Include="..\..\..\.timewarp\dev.jsonc">` (timewarp-architecture-template.csproj:48) and the test at tests/tools/dev-cli-tests/workflow-path-classes-tests.cs:212, which reads Path.Combine(RepoRoot(), ".timewarp", "dev.jsonc"). Change both to read `.tools/timewarp/dev-cli/dev.jsonc` in a separate change (a follow-up to task 641), or a person approves folding those edits into task.md. Then resume this walk.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
