## Goal (implementer restatement)

Make both read `.tools/timewarp/dev-cli/dev.jsonc` when it exists and fall back to `.timewarp/dev.jsonc`, so they work before and after task 643 moves the file. Task 643 then moves the file with no code change, and a later cleanup may drop the fallback.
- Pack the canonical file when it exists, else the legacy file, at the same package path (for example two `Content` items with `Condition="Exists(...)"`). Verify the packed template holds exactly one `.tools/timewarp/dev-cli/dev.jsonc` and no `.timewarp/dev.jsonc`, with the repository's current file.
- Make the test read the canonical path when it exists, else the legacy path. Run it against the current tree.
- Check that the template smoke run and the other `workflow-path-classes` tests still pass. Change no `dev.jsonc` entry and move no file; the move is task 643's.
- After this merges, resume task 643 (`ganda task work 643`) and tell Flow 273 that it can continue.

## Session

2026-12-21 — Implementing task 644 in the claimed worktree.

The post-merge handoff remains open. Resume task 643 and notify Flow 273 (wave `20261221T084151Z-3bfd38`) once 644 merges.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-21T10:25:40Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session cadebc38-da90-45d4-98e4-e69d17ab264b, max-turns 80, artifacts verdict.json — 2026-12-21T10:27:09Z

## Results

The template pack and workflow classification test now prefer `.tools/timewarp/dev-cli/dev.jsonc` and fall back to `.timewarp/dev.jsonc`. A single MSBuild content item keeps the package destination canonical before and after task 643 moves the file. The repository configuration is unchanged.

### How to validate

- Smoke with the current legacy file using the commands below. Expect the workflow rules to pass and the generated app to use only the canonical path.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/tools/dev-cli-tests/workflow-path-classes-tests.cs` passed all seven classes, including Classify_Given_. This project test has no standalone JARIBU_MULTI guard.
- `./bin/dev check-version` passed for 2.0.0-beta.43.
- `dotnet msbuild <template-project> -getProperty:DevConfigPath` selected the canonical path in an isolated copy with both files present.
- Python `zipfile` inspection of TimeWarp.Architecture.2.0.0-beta.43.nupkg found exactly one dev.jsonc at `content/templates/TimeWarp.Architecture/.tools/timewarp/dev-cli/dev.jsonc`. It matched the legacy source byte for byte.
- `./bin/dev template-smoke` passed the default generated app build, CLI checks and generated tests.
- `ganda repo audit --fix` passed all 47 checks with 0 warnings.

### Review disposition

- Round 1, effort 1, roster `general` (review oracle, claude-opus-5-5), reviewed `c29ba4fcecae050d4f16cf3f33d154b2738cba2b`.
- Findings: 0 (bug 0, suggestion 0, nit 0). Disposition: `clean`.
- Paths: `review/review-framework.md`, `review/round-1/` (host-rendered `general.md`, `merged.md`, `verdict.json`).

## Review

- Round 1: Done
