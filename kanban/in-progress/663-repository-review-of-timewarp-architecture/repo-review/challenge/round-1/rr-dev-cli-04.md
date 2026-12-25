# RR-dev-cli-04 by grok-4.7 (reviewer-grok)

I'll judge only RR-dev-cli-04 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims a compose migrate fallback can target another app. I'll read the cited code and the test that pins that fallback.

RR-dev-cli-04 Revise

The fallback is real. `ChooseComposeProject` returns the sole running project when no compose file sits under this checkout (`tools/dev-cli/services/deploy/deploy-compose.cs:101-104`). `deploy-operate-compose-given-tests.cs:51` pins that: repo `/repo` selects the project whose file is `/elsewhere/compose.yaml`. Migrate then execs service `postgres` and database `postgres-db` (`deploy-compose.cs:116-121`, `deploy-migration-history.cs:26-32`). Those names are fixed for every generated app (`source/container-apps/aspire/projects/aspire-app-host/constants.cs:82-83`, `deploy-operate.cs:36-37`). The plan prints the project only inside the piped command (`deploy-migrate-command.cs:168-171`). `--yes` skips the prompt (`:172`, `:362-364`), and `dev deploy` calls this step with `--yes`. Zero projects and two or more outside the checkout already refuse (`deploy-compose.cs:106-108`). An explicit `--project-name` still wins (test line 49). A file under this checkout wins even when another project is running (test line 50).

The impact mechanism does not hold for the stated trigger. The pack excludes `source/container-apps/web/platform/postgres/migrations/**` (`.template.config/template.json:34`). `dev db init` scaffolds a new timestamped `Initial` (`db-init-command.cs:52-53`). Two generated apps do not share migration ids. The script applies a migration whose exact id is absent from `__EFMigrationsHistory` (`deploy-migrate-command.cs` Design: only pending migrations apply). On a database that already has the template tables under other ids, the first `CREATE` fails and `ON_ERROR_STOP` stops the run. On an empty `postgres-db`, the whole script applies and writes this app's ids. Skipping a shared prefix and applying the rest happens when the histories match and then diverge: two worktrees of one repo, which this org produces.

The Design regions record the fallback and give no safety reason (`deploy-compose.cs:7-12`, `deploy-migrate-command.cs:19-21`, option text at `:68`). Task 287 records the same order. Deleting the fallback is still the right remedy. A compose file reached by another path keeps working through `--project-name` (test line 52).

Corrected claim: Opportunity. `dev deploy migrate --target compose` uses the only running Compose project when none of its compose files are under this checkout, so with `--yes` (or a confirmed prompt) this app's script is piped into that project's `postgres` / `postgres-db`. Trigger: produced. This checkout has no running in-tree project and exactly one other template app, or another worktree of this repo, is running. Impact: an empty database receives this app's schema and migration ids; a worktree with the same committed ids receives only the migrations this checkout adds; a generated app that already migrated under different ids fails the first `CREATE` and stops. Fix: refuse that case the way several projects are refused, require `--project-name`, print the project on its own line, and change the Design text plus the tests at lines 51 and 52.

Status: complete
