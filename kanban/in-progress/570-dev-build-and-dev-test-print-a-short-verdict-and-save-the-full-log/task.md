# dev build and dev test print a short verdict and save the full log

## Description

Agents pipe `./bin/dev build` through `tail`, `grep`, or `head` because the output is long.
The filter hides the result, and the agent then runs the whole build again to read it.

Three occurrences, in two repos:

- Task 569 implement oracle, 2026-12-05T15:13:24Z:
  `./bin/dev build 2>&1 | grep -E "error|warning|Build succeeded|Build FAILED|Warning\(s\)|Error\(s\)" | head -20`
  printed nothing after 119s. The agent rebuilt to a log file (91s).
- Task 569 fix pass, 15:41:06Z: the same shape with `grep … | sort -u | head`, nothing after
  92s, then a 62s rebuild.
- timewarp-flow task 228 audit fix (timewarp-ganda 799): the build was piped through
  `head -20` and `sort -u`, then a second full sweep ran to read the errors.

Two causes sit in the dev CLI:

- The grep asked for MSBuild's words. `dev build` ends with `Build completed successfully!`
  or `Build failed!`. None of the grep's terms match a clean build, so a pass printed nothing.
- The pipe hides the exit code. Every failed build and test in both 569 sessions reached the
  harness as ok.

The fix is the command, not a rule for agents: when the default output is short and complete,
there is nothing to filter.

## Requirements

- `dev build` and `dev test` print little by default: each error or failed test, and one
  fixed last line with the verdict, the counts, the elapsed time, and the path of the full log.
- The full output is always written to a known path, on pass and on fail. A second run does
  not have to happen to read it.
- The verdict line has one fixed shape on pass and one on fail, so one pattern matches both.
- The exit code is unchanged: non-zero on failure.
- CI still gets what it needs to diagnose a red job. Say in `## Notes` whether CI keeps the
  long output or reads the saved log.
- The dev CLI ships in generated apps. The change lands in the template source, and
  `tw-dev-cli` states the output shape in the same commit.
- Find out first where the long output comes from (the `TSFILE:` lines, per-project build
  lines, MSBuild summaries) and write that in `## Notes` before changing anything. Remove
  output at its source where that is possible.
- If the right home is the TimeWarp.DevCli package and not this repo's `tools/dev-cli/`, stop
  and say so in `## Notes`. Do not open work in another repo from this task.

## Goal (implementer restatement)

Agents filter `dev build` and `dev test` through `grep`, `tail`, or `head`, lose the result and the
exit code, and then run the build again. Make the default output short and complete so there is
nothing to filter.

Acceptance:

- Default `dev build` and `dev test` print only the step lines, each error (build) or each failed
  test (test), and one last line: the verdict, the counts, the elapsed time, and the full log path.
- The verdict line has one shape for pass and fail and for both verbs, so one pattern matches all
  four, and the 569 grep line matches it.
- The full output goes to a fixed path under `artifacts/` on every run, pass or fail.
- Exit code stays non-zero on failure.
- CI can still diagnose a red job; `## Notes` says how.
- `tw-dev-cli` describes the output shape in the same commit.
- `## Notes` records where the long output came from before the change.

## Checklist

- [x] Source of the long output written in `## Notes`
- [x] Short default output and fixed verdict line for `dev build`
- [x] Same for `dev test`
- [x] Full log saved on pass and fail, path on the verdict line
- [x] `tw-dev-cli` updated in the same commit
- [x] Replay: the 569 grep line run against the new output shows the verdict
- [x] `dev build`, `dev template-smoke`, `dev lint-skills` (`ganda repo audit` is the host audit step)

## Session

- Created: cb427266-7aab-44f5-af30-2ee1b5de2505 (2026-12-06)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 4a16ded2-eb97-4a28-9690-e2a4601b18e0, max-turns 500, Done — 2026-12-06T00:26:44Z
- Review oracle: general (Grok 4.7), session 75e4148f-da7c-402c-ba6d-930af9a3be46, effort 2, roster general, round 1, disposition clean — 2026-12-06
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 75e4148f-da7c-402c-ba6d-930af9a3be46, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-06T00:36:41Z

## Results

`dev build` and `dev test` now print only step lines, the errors of a failed build step (each once),
the failed tests of a failed test run (message and source line), and one verdict line last:
`dev <build|test>: <PASS|FAIL> <counts> in <seconds>s; full log: <path>`. Build counts are
`N Error(s), N Warning(s)`, so the grep the task 569 agent wrote for MSBuild output now finds the
verdict on pass and on fail. Test counts are test runs. The whole tool output is written to
`artifacts/dev-logs/build.log` or `test.log` on every run, pass or fail, and the exit code is still
non-zero on failure. `--verbose` streams everything as before and still writes the log. On GitHub
Actions a failed command also prints the whole log in a collapsed group. The rules live in
`tools/dev-cli/services/build-output.cs` and `dev-log.cs`, and `tw-dev-cli` describes the shape.

### How to validate

Gates (recorded once; the review reads this record):

- `./bin/dev build` (after `self-install` of this branch): exit 0, `dev build: PASS 0 Error(s), 0 Warning(s) in 66.7s; full log: <worktree>/artifacts/dev-logs/build.log`
- `./bin/dev test tests/tools/dev-cli-tests/build-output-tests.cs tests/tools/dev-cli-tests/dev-log-tests.cs`: exit 0, `dev test: PASS 6 passed, 0 failed`
  - `tests/tools/dev-cli-tests/build-output-tests.cs`: 5 class runs passed (Select, Verdict, FailedStepLines, FailureLines, DevCliRunfile)
  - `tests/tools/dev-cli-tests/dev-log-tests.cs`: 1 class run passed (DevLog)
- `./bin/dev lint-skills`: exit 0, 17 of 17 skills passed
- `./bin/dev template-smoke` (default variant): exit 0, `Template smoke SUCCEEDED`; the generated app's `dev build` passed
- `./bin/dev deps check`: not run, no package reference changed

Replays (temporary files, removed before commit):

- 569 grep on a green build: `./bin/dev build 2>&1 | grep -E "error|warning|Build succeeded|Build FAILED|Warning\(s\)|Error\(s\)" | head -20` printed `dev build: PASS 0 Error(s), 0 Warning(s) in 61.7s; full log: …`
- Same grep with a compile error in a temporary dev-cli-tests file: printed the two `error` lines and `dev build: FAIL 2 Error(s), 0 Warning(s) in 13.8s; full log: …`; `dev build` exit 1.
- `dev test` on a temporary class with one assertion failure and one throw: printed `failed One_Should_Fail` with the Shouldly message and `zz-temp-fail-tests.cs:14`, `failed Three_Should_Throw` with `boom` and line 24, then `dev test: FAIL 1 passed, 1 failed`; exit 1; `test.log` held the whole MTP output.
- `GITHUB_ACTIONS=true ./bin/dev test --project nonexistent-xyz`: printed `::group::Full log …`, `::endgroup::`, then the FAIL verdict.

Smoke:

```bash
dotnet run --file tools/dev-cli/dev.cs -- self-install
./bin/dev build
# Expect: a few step lines, then `dev build: PASS 0 Error(s), 0 Warning(s) in <s>s; full log: <repo>/artifacts/dev-logs/build.log`
./bin/dev test tests/tools/dev-cli-tests/build-output-tests.cs
# Expect: one result line per class run, a table, then `dev test: PASS 5 passed, 0 failed in <s>s; full log: <repo>/artifacts/dev-logs/test.log`
```

### Review

Round 1, effort 2, roster general. Counts: bug 0, suggestion 0, nit 0 (all open/fixed/wontfix zero). Disposition: clean. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. The wording mismatch in `## Learnings` did not change the product.

## Review

- Round 1: Done

## Notes

- Where the long output came from (before the change): `dev build` already captured MSBuild by
  default and printed one success line, but a failed step printed the step's whole captured
  output. That output is MSBuild's console logger at normal verbosity: the per-project
  `name -> path.dll` lines, about 180 `TSFILE:` lines from web-spa's TypeScript compile, and the
  closing summary that repeats every error plus `N Warning(s)` / `N Error(s)` / `Time Elapsed`.
  `dev test` printed every run's whole MTP output by default (`--quiet` hid passing runs) and the
  whole output of a failed build step. Neither command saved its output, and the success line was
  `Build completed successfully! (…)`, which no MSBuild-word grep matches.
- Removing at the source: the `TSFILE:` lines come from Microsoft.TypeScript.MSBuild, which runs
  `tsc --listEmittedFiles` with `ConsoleToMSBuild` and reads those lines to learn which files it
  emitted; turning them off means overriding the package's target. The per-project lines and the
  summary are MSBuild's own. None of it is removed: all of it now goes only to the log, which is
  meant to be complete, and none of it reaches the terminal by default.
- CI keeps what it needs: `dev workflow` runs the same handlers, so a red CI build prints its error
  lines and a red test run its failure blocks, and on GitHub Actions (`GITHUB_ACTIONS=true`) a failed
  command also prints the whole saved log inside a collapsed `::group::`. No artifact upload and no
  rerun is needed to read it.
- Home: `build` and `test` are this repository's own endpoints under `tools/dev-cli/endpoints/`.
  TimeWarp.Nuru.DevCli ships only `clean`, `self-install`, and `check-version`, so the change
  belongs here and ships to generated apps with the dev CLI.
- The test verdict counts test runs (a project, a project filtered to one class, or a runfile), not
  test cases: Jaribu runfiles and MTP report test cases in different shapes, and runs are what the
  summary table already lists.

- Evidence: task 569 walk, PR #764. Transcripts `f30bdbfd-5298-4698-accc-a3806716fa63` and
  `95dcb08c-1d1c-4a82-ba0a-1d556201b7d4` under the Claude config's `projects/` folder for the
  task-569 worktree. Walk files:
  `~/.timewarp/ganda/walks/TimeWarpEngineering/timewarp-architecture/569/20261205t150648z`.
- Related: timewarp-ganda 803 (the agent `tail` that saves a cut stream did not act in that
  walk) and timewarp-ganda 799.
- A `grep` wrapper like the `tail` one was considered and held until this task and ganda 803
  are in.
- This came from `/tw-correct`. The rule-to-enforcer row for the class is added when the
  check exists.

why: Steven 2026-12-06 "file 1 and 2", after the task 569 walk retro and `/tw-correct`

## Learnings

- Misread (wording only): the Goal says the task-569 grep matches the one verdict shape for both verbs and both outcomes. The task shows that grep only against `dev build`, and it asks for one pattern that matches pass and fail. Test verdicts are `N passed, N failed`, so that grep does not match them. Build verdicts keep `Error(s)` and `Warning(s)`, and `^dev (build|test): (PASS|FAIL) ` matches all four. The implementation follows the task. No product change.
