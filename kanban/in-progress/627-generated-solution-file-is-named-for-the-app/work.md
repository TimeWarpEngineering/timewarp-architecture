# Work

## Goal (implementer restatement)

`dotnet new timewarp-architecture -n Crunchit` must write the solution as `crunchit.slnx`, the app name run through the template's existing `appNameKebab` symbol, plus `.slnx`. The same generation must rewrite every copy of the literal `timewarp-architecture.slnx` that ships in the app, so the dev CLI (`dev build` and `dev test`), Aspire config, the generated CI workflow, skills, and docs all point at that file. This repository keeps its own solution named `timewarp-architecture.slnx`. A generation check must fail when the solution file has the wrong name or when `dev build` / `dev test` still look for the template's name. `dev build` and `dev test` in a generated app must succeed because they open the renamed file.

## Results

`dotnet new` now names the solution from `appNameKebab` plus `.slnx` (`Contoso.Shop` becomes `contoso-shop.slnx`, `NorthwindTraders` becomes `northwindtraders.slnx`). The new `appSolutionFile` symbol renames `timewarp-architecture.slnx` and rewrites that literal in shipped files, including the dev CLI, so `dev build` and `dev test` open the app's file. This repository keeps `timewarp-architecture.slnx` because the symbol runs only at generation. Template smoke checks the dotted name and the default app, and the architecture-start sandbox checks the generated NorthwindTraders app.

A full `dev test` of every project in a generated app was not a separate gate. Template smoke ran the generated solution build (0 warnings, 0 errors), the generated `dev build`, and the generated test suites it already runs (standalone feature tests plus the web, api, and timewarp-testing aggregators). The sandbox then ran `dev test --project timewarp-testing --no-build` in that app, which passed. `./bin/dev deps check` was not run; no package reference changed.

### How to validate

Smoke: `dotnet new timewarp-architecture -n Contoso.Shop` (or the architecture-start sandbox, which uses `-n NorthwindTraders`).

Expect: the output directory contains `<kebab>.slnx` and does not contain `timewarp-architecture.slnx`. `tools/dev-cli/endpoints/build-command.cs` and `test-command.cs` name `<kebab>.slnx`. `dev build` in the generated app exits 0. This repository's solution file is still `timewarp-architecture.slnx`.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 172.3s
- `./bin/dev test tests/tools/dev-cli-tests/template-smoke-solution-file-tests.cs tests/tools/architecture-start-sandbox/architecture-start-sandbox-tests.cs` — PASS 2 passed, 0 failed in 481.0s
- `tests/tools/dev-cli-tests/template-smoke-solution-file-tests.cs` — passed in 6.2s (csproj test, fast)
- `tests/tools/architecture-start-sandbox/architecture-start-sandbox-tests.cs` — passed in 467.5s (runfile). The edited helper `architecture-start-sandbox-support-tests.cs` has no `#if !JARIBU_MULTI` guard and declares no test class, so the gate ran this runfile, which includes it. Inside that run, template smoke reported the generated solution file for `contoso-shop` and `smokedefault`, the generated `dev build` passed, and `dev test --project timewarp-testing --no-build` passed in 0.5s.

### Review disposition

- Rounds: 1. Roster: general. Effort: 2 (by-diff budget, 319 lines).
- Final counts: bug 0, suggestion 0, nit 0 (open 0, fixed 0, wontfix 0).
- Disposition: clean. No findings were raised, and no wontfix or escalation.
- The reviewer read the diff and the record above and ran no build, test, or audit.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Checklist additions

## Refactor proposal

## Spec corrections

## Session

- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a28069-7084-7952-88bb-52357aa1db32, max-turns 500, Done — 2026-12-16T20:21:23Z
- Review oracle: general reviewer, Claude Opus 5.5 (claude-opus-5-5), effort 2, turn cap 120, round 1, disposition clean — 2026-12-17
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d2717413-9d90-44be-8846-fe59dc1d650a, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-16T20:25:27Z

## Review

- Round 1: Done

## Parked

2026-12-16 at ci: No CI checks ran on PR #832 into fix/crunchit-regen (waited 10m; saw no workflow run for head bfe0c2a); a workflow on fix/crunchit-regen triggers pull_request, but no check registered; checked .github/workflows/workflow.yml on fix/crunchit-regen: its pull_request trigger has no paths filter, so a filter is not the cause; GitHub starts no pull_request run while a pull request conflicts with its base, and a later push to fix/crunchit-regen starts none; once the head merges cleanly with fix/crunchit-regen, a push to the head starts a run. Refusing merge. Exception only: --allow-no-ci merges unverified.

No failing command output.
