# RR-slices-13 by grok-4.7 (reviewer-grok)

I'll judge only RR-slices-13 against the review standard, the finding, and the cited code. Reading those sources first.

The recorded claim is that a generated app inherits the template's full migration history. I'll check that against the current template, migrations, and init path.

RR-slices-13 Refute

The claim does not hold on current master. A generated app does not receive this repository's migration history, the evidence gap is closed by an enforced rule, and the cited broken migration is gone.

Trigger. `.template.config/template.json:34` excludes `source/container-apps/web/platform/postgres/migrations/**` under condition `(true)`, so the exclusion applies with postgres on. With postgres off, `template.json:141-143` excludes `source/container-apps/web/platform/postgres/**` as well. The migrations directory now holds four files for this repository only: `20261223154415_Initial.cs`, its Designer, `PostgresDbContextModelSnapshot.cs`, and the partial `initial-seed-indexes-and-rollback.cs`. There is no `20261212120000_FixAgentHumanLinkOpenIndexFilter` under `source/`; that name remains only in `kanban/done/606-…`.

Counterexamples. `TemplateSmokeDevCli.AssertDevCliShipped` fails when a generated app still has that directory (`tools/dev-cli/services/template-smoke/template-smoke-dev-cli.cs:76-79`). `dev db init` scaffolds `Initial` from the app's own model only when the directory has no `.cs` files, and it keeps whatever history is already there (`tools/dev-cli/endpoints/db-init-command.cs:27-53`). The same smoke requires that the first init write exactly three `.cs` files and that a second init leave them unchanged (`template-smoke-dev-cli.cs:205-219`). `AppFeatures.RequireMigrationHistory` stops `dev run`, `dev db add-migration`, `dev publish`, `dev deploy`, and `dev deploy migrate` until a snapshot and a non-designer migration file exist (`app-features.cs:43-57`, called from `run-command.cs:97`, `db-add-migration-command.cs:61`, `aspire-publish.cs:55`, and `aspire-deploy-preflight.cs:59-61` for both deploy and migrate).

Impact and remedy. Generated apps do not keep or run this repository's history. The rule the finding said was missing is now the code: pack no migrations, and let `dev db init` create the app's first migration. `tw-architecture-start` step 10, `tw-aggregate-pattern` schema evolution, and `tw-slice-isolation` say the same thing. The proposed smoke check is already the failure at `template-smoke-dev-cli.cs:76-79` and `:205-219`. Nothing in the original claim remains to revise.

Status: complete
