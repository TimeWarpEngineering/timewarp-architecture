# RR-template-01 by grok-4.7 (reviewer-grok)

I'll judge only RR-template-01 against the review rubric, the finding's evidence, and the cited code. Reading the standards and that finding first.

The finding says a generated app cannot run `dev db init` because the EF tool manifest is not packed. I'll check that claim against the pack list and the commands that call `dotnet-ef`.

RR-template-01 Uphold

The claim holds on master `bc91c56f2`. A default generated app has no `dotnet-ef` manifest, so `dev db init` cannot scaffold the migration history that `dev run`, publish, and deploy require.

Trigger. The pack allow-list in `timewarp-architecture-template.csproj:24-75` never includes `.config/dotnet-tools.json`, and `.template.config/template.json` does not add it. That file is the only pin: `dotnet-ef` `11.0.1` at `.config/dotnet-tools.json:12-17`, with `"isRoot": true` at line 3. `template.json:34` also excludes `source/container-apps/web/platform/postgres/migrations/**`, so a generated app with web and postgres has the context and no migration `.cs` files. `db-init-command.cs:27-53` then restores the startup project and calls `ScaffoldAsync`. That method (`db-add-migration-command.cs:85-114`) runs `dotnet tool restore` and then `dotnet tool run dotnet-ef`. SDK `11.0.101` `ToolRestoreCommand.ExecuteAsync` catches `ToolManifestCannotBeFoundException`, prints the missing-manifest line, and returns 0, so the restore check passes. `ToolRunCommand` then fails: `LocalToolsCommandResolver.ResolveStrict` returns null and the CLI throws "Cannot find a tool in the manifest file that has a command named 'dotnet-ef'." `tools/dev-cli/endpoints/db-init-command.cs` is absent from tag `v2.0.0-beta.46` (`4d08f52ce`) and was added in `62d53eeed` later that day, so the next release is the one that ships this command. `tw-architecture-start` step 10 and `readme.md:57-67` both require `dev db init` before `dev run` on a default app, after `git init`.

Smoke. `template-smoke-dev-cli.cs:205` does run `dev db init`, and `template-smoke-dev-cli.cs:139-146` gives the app its own `.git` so `Git.FindRoot` stays there. The app still sits under `artifacts/template-smoke` (`template-smoke-runner.cs:100-102`). Tool lookup walks parents and stops on this repo's `isRoot` manifest, which lists `dotnet-ef`. The `root = true` `.editorconfig` at the smoke root (`template-smoke-package-cache.cs:57-63`) stops editorconfig search only. Publish smoke generates under `artifacts/template-publish-smoke` and does not run `db init`.

Impact. `AppFeatures.RequireMigrationHistory` (`app-features.cs:51-57`) refuses `dev run` (`run-command.cs:97`), `dev db add-migration` (`db-add-migration-command.cs:61`), `dev publish` (`aspire-publish.cs:55`), and both deploy and `deploy migrate` (`aspire-deploy-preflight.cs:59-61`) until a snapshot and a non-designer migration exist. Init is what creates those files, and init cannot. On a fresh app, `add-migration` stops at that history gate and tells the owner to run init. After history exists, it uses the same `ScaffoldAsync`. A global `dotnet-ef` install does not satisfy `dotnet tool run`.

Checked and left standing. With postgres or web off, the `dev db` files are excluded (`template.json:133-138`) and the history gate returns immediately. An ancestor manifest that already lists `dotnet-ef` can satisfy the walk. The start path is a new repo outside this one, and that walk does not see this repo's file. The diagnostics skill (`skills/tw-dotnet-diagnostics/SKILL.md:11-12`) already says a generated app does not receive the manifest. That covers counters, trace, and gcdump, and it does not put `dotnet-ef` on disk.

Remedy. Pack a manifest that pins `dotnet-ef` `11.0.1`. The diagnostics entries can stay as the skill's add-them step. `httprepl` does not belong in that manifest. Recurrence is the one the finding names: generate the smoke app outside this tree, or place an `isRoot` manifest at the smoke root that does not list `dotnet-ef`, so the parent walk stops before this repo's file.

Status: complete
