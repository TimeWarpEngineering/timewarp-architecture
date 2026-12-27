## Goal (implementer restatement)

Run the template smoke for every file that ships

- Every file that ships starts the template smoke on a pull request and starts a run on a push to master.
- Two exceptions stay: a change that touches only skills runs no smoke, and a change that touches only `kanban/` starts no run.
- A test reads the package's items and fails when either list misses one, apart from those two exceptions. Generate a list from the package instead if that is simpler.
- Delete the six excludes. The generated app stays the same.

- Complete both lists and add the test. Show that it fails when one entry is removed.
- Delete the six excludes, and compare a generated app before and after. The file lists must match.
- Add a case to `tests/tools/dev-cli-tests/workflow-path-classes-tests.cs` for a change to `.editorconfig` alone.
- Run `dev template-smoke`.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.
The stamped `.editorconfig` and `Directory.Packages.props` are added by build targets, not by plain items. The test has to include them.

## Session

- Implementation by Codex in the task 688 claim (2026-12-28).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T17:57:35Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 337ae2ec-1b3a-4256-ba31-56bc30023831, max-turns 80, artifacts verdict.json — 2026-12-27T17:59:44Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T18:27:11Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T18:37:32Z

## Review

- Round 1: Done
- Round 2: Blocked — open M1
- Round 3: Done
## Notes

- Fix pass 3, M1. Keep the name guard limited to packaged sources after deleting the six excludes. Check that artifacts, goldens and the agent identity CLI stay outside the scan.

- Fix pass 2 for PR #903, run 52148936528. The only fast job failure was `TemplateJsonAndPack_Should_MapTheSourceIntoPlace`. It still required the unused workflow exclusion. The test now checks its absence and retains the pack and rename checks.

- Read RR-template-03. The pack also includes `tools/Directory.Build.props`, outside the dev CLI directory. Added that exact PR path and kept the existing `tools/**` push pattern.
- The last push pattern excludes kanban paths even when a file is named `SKILL.md` or `eval.yaml`. Skill changes still start lint.
- The coverage test queries MSBuild's `_PackageFiles` after `_GetPackageFiles` so both stamp targets have run. It checks template-relative package paths, excluding NuGet metadata at the package root. It reads the workflow's block list and checks exact paths and directory globs.
- The first build flagged TWA0038, RCS1246 and CA1307. Split the package test into its own file, indexed the last pattern and made the comparison ordinal.

## Results

Changes to shipped template files now trigger PR smoke and master push CI, including changes to `.editorconfig` alone. A regression test checks both path lists against the evaluated template package, including stamped files. Skills-only changes still skip smoke and kanban-only pushes skip CI. Removing six unused exclusions left the generated file list unchanged. The client-name guard now uses the same package items and applies unconditional template exclusions so stale smoke output cannot cause false failures.

### How to validate

- Smoke by changing only `.editorconfig`. Expect the classifier to select template smoke and the master push filter to match.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- Ran both project-backed files together with `./bin/dev test tests/tools/dev-cli-tests/workflow-path-classes-tests.cs tests/tools/dev-cli-tests/template-package-paths-tests.cs`. Neither has a standalone `#if !JARIBU_MULTI` guard.
  - `workflow-path-classes-tests.cs` passed all 28 cases, including the single-file change.
  - `template-package-paths-tests.cs` passed its package coverage case.
- Negative control with `./bin/dev test tests/tools/dev-cli-tests/template-package-paths-tests.cs` after removing only the push entry for `.editorconfig` failed as expected with `Missing from on.push.paths: .editorconfig`. Restored and byte-checked the workflow before the passing run.
- Packed before and after with `dotnet pack timewarp-templates/source/timewarp-architecture-template`, installed into separate custom hives and ran `dotnet new timewarp-architecture -n CoverageApp` in each. Both sorted relative file lists had 2,327 entries and SHA-256 `b1296fa29f713eca964513ed46921a5c38ee5777ef1c7d4db4c81eaed9fe3fa3`. Only generated ingress port and user-secrets IDs differed in content.
- `./bin/dev template-smoke` passed the default generation, build, CLI and generated tests. The temporary app logged Git metadata warnings before its first commit.
- `ganda repo audit --fix` passed 50 checks with 0 failures and one advisory from `written-paths` for 42 unmatched paths.

#### CI fix pass 2

- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/tools/dev-cli-tests/app-ci-workflow-shape-tests.cs` passed all three classes, including the failing mapping test. This project-backed file has no standalone `#if !JARIBU_MULTI` guard.
- `ganda repo audit --fix` passed with 49 checks, 0 failures and 2 advisories (task 686 active elsewhere and 42 unmatched written paths).

#### Review fix pass 3 (M1)

- Smoke with generated apps still under `artifacts/`. Expect the scan to include the dev CLI and contract fixture and skip the client-name scanner, artifacts, goldens and agent identity CLI.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/tools/dev-cli-tests/{design-system-name-guard-generation-tests,template-package-paths-tests,app-ci-workflow-shape-tests}.cs` passed all six classes. These project-backed files have no standalone `#if !JARIBU_MULTI` guard.
  - `design-system-name-guard-generation-tests.cs` passed both classes with smoke output present, exercising `shipping-source-scan.cs`.
  - `template-package-paths-tests.cs` passed package coverage using the shared `template-package-files.cs` query.
  - `app-ci-workflow-shape-tests.cs` passed all three classes including the workflow mapping case.
- `ganda repo audit --fix` passed 50 checks with 0 failures and one written-paths advisory for 42 unmatched paths.

### Review disposition

- Round 1, effort 1, roster: general. Reviewed commit `04ab48487b3eb4be0799a9f12b37ed9cc175d02a`.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: clean.
- The restatement matches the task, so no misread is recorded.
- The reviewer read the diff and the recorded results. The reviewer did not rerun the build, tests, template smoke or audit.
- Review files: `review/review-framework.md` and `review/round-1/`.
- Round 2, effort 1, roster: general. Reviewed commit `71d11683280d22e3d65ab3df7c2b53dbee890b60`, which adds the CI fix.
- Findings: 1 bug open (M1), 0 suggestion, 0 nit. No final disposition yet.
- M1: the deleted excludes had a second reader. `tests/tools/dev-cli-tests/shipping-source-scan.cs` now scans `artifacts/` and other files that do not ship.
- The reviewer ran one targeted command to check M1: `./bin/dev test --project dev-cli-tests --filter-class ShippingSources_Given_`. It passed in 11.3s with 6,640 source files under `artifacts/`.
- Round 3, effort 2, roster: general. Reviewed commit `af195c2b41a02dc7c75ea5b873436abafd7b5ad2`, which adds the M1 fix.
- Final findings: 1 bug fixed (M1), 0 open, 0 wontfix. Disposition: clean.
- M1: the scan now starts from the package's evaluated items, and the test asserts that no scanned path is under `artifacts/`, `goldens/` or `tools/agent-identity-cli/`.
- The reviewer read the round 3 changes and the recorded results and ran no build, test or audit.
- Review files: `review/review-framework.md`, `review/round-1/`, `review/round-2/` and `review/round-3/`.
