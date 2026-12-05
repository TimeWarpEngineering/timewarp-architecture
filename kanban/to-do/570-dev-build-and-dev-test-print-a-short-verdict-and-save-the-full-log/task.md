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

## Checklist

- [ ] Source of the long output written in `## Notes`
- [ ] Short default output and fixed verdict line for `dev build`
- [ ] Same for `dev test`
- [ ] Full log saved on pass and fail, path on the verdict line
- [ ] `tw-dev-cli` updated in the same commit
- [ ] Replay: the 569 grep line run against the new output shows the verdict
- [ ] `dev build`, `dev template-smoke`, `dev lint-skills`, `ganda repo audit`

## Session

- Created: cb427266-7aab-44f5-af30-2ee1b5de2505 (2026-12-06)

## Notes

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
