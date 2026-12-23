## Goal (implementer restatement)

Generate the initial PostgreSQL migration from each app's model and consolidate template migrations
- Exclude the template's migration chain and snapshot from generated apps. Scaffold one initial migration and snapshot from the resolved app model after instantiation as part of the supported setup flow. Keep PostgreSQL-disabled apps free of this step.
- Make initialization safe to repeat. Preserve existing app migrations, data and normal incremental migration creation. Ensure local Aspire startup and deployment SQL work from a fresh app without requiring an earlier local run.
- Consolidate the template's own development migrations into one current baseline. Check whether tooling requires keeping that baseline in source. Provide a repeatable refresh procedure after model changes and explain how to handle an existing disposable dev database. Never automatically reset a user's database or rewrite an app's history.
- Document setup, which files to commit, subsequent migrations and the template-only refresh workflow.
- Add regression coverage proving schema and snapshot match the generated model, including a model with a table omitted, repeat initialization, a subsequent migration and PostgreSQL disabled. Verify fresh database creation and idempotent deployment SQL. Run repository gates including dev template-smoke --matrix.

## Session

2026-12-23 — Implement task 668 in the claimed worktree.

The template keeps a compiled baseline for Aspire, SQL generation and database tests. Replaced 39 historical migrations and retired tests that depended on superseded intermediate schemas. Product roles and grants now come from model seed data. Old disposable volumes need explicit operator action as described in documentation/developer/guides/postgres-baseline.md. No database is reset by initialization.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-23T16:57:56Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ad3152bc-8536-497d-bd62-697c08f48628, max-turns 200, artifacts verdict.json — 2026-12-23T17:01:50Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-23T17:15:15Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-23T17:43:18Z

## Results

Generated apps now scaffold their own initial PostgreSQL migration with `dev db init` after slice selection. The command leaves existing history intact and needs no running database. The template keeps one development baseline. Regression checks cover omitted tables, repeat initialization, incremental migrations, PostgreSQL-off generation, server boot and SQL replay.

PostgreSQL detection now uses the context file. Run, publish, deploy, deploy migrate and incremental scaffolding direct fresh PostgreSQL apps to `dev db init`. The snapshot check allows later seed changes without rewriting the first migration.

### How to validate

Smoke with the following gates. Expect an app-owned migration pair and snapshot, no changes on repeat, and no database commands without web and PostgreSQL.

- `./bin/dev build` passed with 0 warnings and 0 errors after removing stale EF inventory entries and fixing the inventory scan of the scaffolder.
- `./bin/dev check-version` passed at 2.0.0-beta.47.
- `./bin/dev lint-skills` passed all 17 skills and both eval specs.
- `./bin/dev test <files>` passed 11 groups in one call. These project tests have no standalone JARIBU_MULTI guard. The CLI selected their classes.
  - tests/container-apps/web/web-infrastructure-tests/ef-pending-migrations-probe-tests.cs passed, including fresh database SQL replay and snapshot agreement.
  - tests/container-apps/web/web-infrastructure-tests/ef-role-store-tests.cs passed.
  - tests/container-apps/web/web-infrastructure-tests/role-migration-seed-tests.cs passed.
  - tests/container-apps/web/web-server-integration-tests/features/settings/site-settings-boot-pending-migrations-tests.cs passed.
  - tests/tools/dev-cli-tests/db-ef-tests.cs passed.
  - tests/tools/dev-cli-tests/template-smoke-dev-cli-tests.cs passed.
- `./bin/dev template-smoke --matrix` passed all eight variants and dotted-name generation. SmokeDefault omitted protected_secrets before initialization and restored it with an incremental migration.
- In SmokeDefault, `dotnet ef migrations has-pending-model-changes` reported no changes. Applied `dotnet ef migrations script --idempotent` twice with psql ON_ERROR_STOP on a fresh isolated PostgreSQL 16 container. Both runs succeeded with two migration history rows, four roles and the restored secrets table. The container was removed.
- `ganda repo audit --fix` passed 45 checks with zero failures and one notice about unrelated task 663. The initial audit flagged the 649-line EF output. Split the template baseline into partial files at the seed boundary and documented the repeatable helper. The template excludes both parts. Rebuilt with zero warnings and errors and rechecked the probe and seed test files together after the split, all three groups passed.

### Round 1 fixes

M1 separates the PostgreSQL marker from migration readiness and covers directory exclusions and fresh apps. M2 removes the first-migration seed assertion. M3 updates Design regions and removes references to retired migrations. M4 aligns the setup skills and reserves first scaffolding for init.

Smoke a fresh PostgreSQL checkout before initialization. Expect run, publish, both deploy paths and add-migration to exit with a prompt to run `dev db init`. After initialization expect incremental scaffolding to work.

- `./bin/dev build` passed with zero warnings and errors after removing two unused global imports from the deleted test.
- `./bin/dev test <files>` passed 15 groups in one call. The CLI selected project classes because these files have no standalone JARIBU_MULTI guard.
  - tests/tools/dev-cli-tests/app-features-tests.cs passed.
  - tests/tools/dev-cli-tests/db-ef-tests.cs passed.
  - tests/tools/dev-cli-tests/deploy-pipeline-tests.cs passed.
  - tests/container-apps/web/web-infrastructure-tests/agent-human-link-open-index-tests.cs passed.
  - tests/container-apps/web/web-infrastructure-tests/ef-pending-migrations-probe-tests.cs passed.
- In a temporary checkout with web, yarp and PostgreSQL markers and no history, `dev run`, `dev publish compose`, `dev deploy --target compose`, `dev deploy migrate --target compose` and `dev db add-migration Foo --dry-run` each exited unsuccessfully and named `dev db init` as expected.
- `./bin/dev lint-skills` passed.
- `ganda repo audit --fix` passed 45 checks with zero failures and one unrelated warning for task 663.

### CI fix for PR #890

Run 51392402281 failed RawInitLiteral_Should_AppearOnlyInGitNewRepo. The tracked C# scan now excludes only the database route expression and smoke invocation in their respective files. Git initialization still belongs to GitNewRepo.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/tools/dev-cli-tests/git-new-repo-tests.cs` passed the GitNewRepo_.InitAsync_Given_ group. The file has no standalone JARIBU_MULTI guard, so the CLI selected its project class.
- Smoke the two replacement rules in memory by appending a raw Git init call to each source string. Expect only the database expressions to disappear. Both retained the injected literal.
- `ganda repo audit --fix` passed 45 checks with zero failures and one unrelated warning for task 663.

### Review

- Round 1, effort 3, roster `general`: 2 bugs and 2 suggestions open (M1-M4), 1 nit `wontfix` (M5). Sent to a fix pass.
- The implementer restatement matches the task. No misread recorded.
- One targeted command ran: `./bin/dev test tests/tools/dev-cli-tests/app-features-tests.cs` (passed). It checked whether the unconditional migrations exclude broke the feature-marker test. It passes only because its `Covers` helper does not match `dir/**` against the bare `dir` marker (M1).
- Round 2, effort 2, roster `general`: the fix delta resolves M1-M4. Two new nits are recorded as `wontfix`.
  - M6: `ef-payment-state-tests.cs:6` and `credential.cs:42` still mention deleted migrations. Comment text only.
  - M7: `dev template-smoke` was not rerun after the round 1 fixes. PR CI runs the default variant and the nightly run covers the matrix.
- Round 2 ran no build, test or audit commands.
- Round 3, effort 2, roster `general`: the CI fix in `1f0f6dfdf` is correct and raises no new finding. The scan still fails on a raw Git init call in either exempted file.
  - M7 is narrowed: PR CI run 51392402281 passed `template-smoke` on the round 1 fixes. Only the flag-off variants wait for the nightly matrix.
  - PR #890 has no CI run on `1f0f6dfdf`, because this file conflicts with master there. The local branch tip merges cleanly, so CI starts after the host pushes it.
- Round 3 ran no build, test or audit commands.
- Final counts: 2 bugs `fixed`, 2 suggestions `fixed`, 3 nits `wontfix` (M5, M6, M7), 0 open.
- Disposition: `accepted-exceptions`.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`, `review/round-3/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
- Round 3: Done
