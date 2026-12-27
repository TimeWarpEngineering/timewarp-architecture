## Session

Task 689 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T20:15:41Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a844abb0-bfdb-4fa4-9cb4-32188803b66f, max-turns 80, artifacts verdict.json — 2026-12-27T20:17:41Z

## Goal (implementer restatement)

Ship the tool manifest so that dev db init works in a generated app
- A generated app with web and Postgres contains `.config/dotnet-tools.json` with `dotnet-ef` pinned, and `dev db init` works from a new folder with no other setup.
- The shipped manifest does not include `httprepl`. `skills/tw-dotnet-diagnostics` says that an app adds the diagnostic tools itself; keep the skill and the manifest in agreement.
- The `dotnet-ef` version has one source, or a check fails when the shipped version differs from this repository's.
- An app without web or Postgres does not receive an unused manifest.
- The smoke app cannot see this repository's manifest, so the smoke proves what a user gets.
- `dev db init` and `dev db add-migration` name the missing manifest when there is none.
- First isolate the smoke app from this repository's manifest, and record that `dev db init` fails there.
- Ship the manifest, and record that the same smoke passes.
- Add the new file to the lists that 688 completes. Its test should demand this.
- Run `dev template-smoke --matrix`, because the file depends on template flags.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Baseline

With an empty isRoot manifest in artifacts/template-smoke/.config, `./bin/dev template-smoke` exited 1. SmokeDefault reached `dev db init`, restored tools and failed scaffolding Initial. The SDK reported “Cannot find a tool in the manifest file that has a command named 'dotnet-ef'.”

## Results

Generated apps with web and Postgres now ship an EF-only local tool manifest so the first migration can run in a fresh repository. The package test compares the entire dotnet-ef entry with the repository pin and checks both CI path lists. An empty root manifest isolates the generated smoke apps from parent tools. Both scaffolding commands identify a missing app manifest, and the diagnostics skill explains how to add optional tools.

### How to validate

- Smoke a fresh default app with Git initialized. Run `dev db init` twice and `dev db add-migration RestoreSecrets` after restoring the model change. Expect the second init to leave history unchanged and the delta to contain only the restored table.
- Expect the manifest only with web and Postgres, with dotnet-ef 11.0.1 and no other tools. In the baseline generated app without a manifest, the rebuilt CLI's `db init` and `db add-migration CheckManifest` both exited 1 and named `.config/dotnet-tools.json`.
- `./bin/dev build` passed with 0 warnings and 0 errors after correcting TWA0023 in the test.
- `./bin/dev test tests/tools/dev-cli-tests/{template-package-paths,workflow-path-classes,template-smoke-dev-cli,app-features,db-ef}-tests.cs` passed 14 classes in one call. These are project-backed files without standalone guards.
  - `template-package-paths-tests.cs` passed the EF entry and workflow coverage checks.
  - `workflow-path-classes-tests.cs` passed all seven classes.
  - `template-smoke-dev-cli-tests.cs` passed command discovery.
  - `app-features-tests.cs` passed feature marker checks.
  - `db-ef-tests.cs` passed all four classes.
- `./bin/dev check-version` passed for all 12 packages.
- `./bin/dev lint-skills` passed with the pinned vally 0.19.0 installed under artifacts after the active Node shim could not resolve it.
- `./bin/dev template-smoke --matrix` passed all eight variants. The isolated SmokeDefault scaffolded Initial and RestoreSecrets and preserved history on repeated initialization. SmokeNoWeb and SmokeNoPostgres omitted the manifest.
- `ganda repo audit --fix` passed 49 checks with 0 failures. The two advisories concern a separate live task (693) and 42 unmatched written paths.

### Review

- Round 1, effort 1, roster `general`, on `75c4437b1`: 0 findings (bug 0, suggestion 0, nit 0).
- Disposition: clean. The restated goal matches the task. The reviewer read the diff and this record and did not re-run the gates.
- Files: `review/review-framework.md`, `review/round-1/`.

## Review

- Round 1: Done
