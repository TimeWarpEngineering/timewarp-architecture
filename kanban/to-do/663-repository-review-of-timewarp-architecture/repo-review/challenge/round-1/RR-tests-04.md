# RR-tests-04 by grok-4.7 (reviewer-grok)

I'll judge only RR-tests-04 against the review standard, the finding's evidence, and the cited code.

The claim is that both “one migration behind” tests now migrate to an empty database. I’ll read those tests and the migration they target.

RR-tests-04 Revise

Corrected claim: Opportunity. With only `20261223154415_Initial` compiled, both tests call `MigrateAsync("0")`. EF Core 11 creates `__EFMigrationsHistory` and applies no migration, so `identity.site_settings` is absent. A startup check that only asks whether that table exists still waits, and both tests stay green. That misses the 2026-10-14 incident, where the table was present and `AssistantName` was missing (42703). The probe case is a different database from `Fresh_Database_Should_Report_Every_Migration_Without_Error`: the fresh database has no history table and takes the probe short-circuit; this one has an empty history table and calls `GetPendingMigrationsAsync`. With one migration the pending id list matches. Fix: migrate to latest, delete the newest `__EFMigrationsHistory` row, and in the boot test insert that row back.

Locations match. `site-settings-boot-pending-migrations-tests.cs:46` and `ef-pending-migrations-probe-tests.cs:144` both pass `"0"` when `GetMigrations()` has length 1. The only `[Migration]` is `20261223154415_Initial` (`20261223154415_Initial.Designer.cs:15`); `PostgresDbContextModelSnapshot` records that same id. `Migration.InitialDatabase` is `"0"`. In `Migrator.MigrateAsync` (EF Core 11.0.1), `CreateIfNotExistsAsync` runs before `PopulateMigrations`. For target `"0"` with nothing applied, `migrationsToApply` and `migrationsToRevert` are both empty, so `Initial.Up()` never runs. Product tables, including `identity.site_settings`, are absent. The history table is present and empty.

Trigger holds. Every run of these tests in this repo hits that branch. The same single migration ships in a generated app until a second migration is added.

Impact holds in substance and is overstated in two phrases. The boot Design region says the database is migrated to the second-to-last migration so the server stays blocked even though the table exists. The incident named there is 42703 on `SiteSettings.AssistantName` after a check that only looked for `identity.site_settings`. With that table absent, that check still waits, the boot test's "started while pending" throw does not fire, and `pending.ShouldBe([migrations[^1]])` passes because the only pending id is `Initial`. "No tables" is too strong: `__EFMigrationsHistory` is created. "The same state as the empty database case" is too strong for the probe. `Fresh_Database_Should_Report_Every_Migration_Without_Error` never migrates. `EfPendingMigrationsProbe.GetPendingMigrationsAsync` returns `GetMigrations()` when `to_regclass` misses the history table (`ef-pending-migrations-probe-infrastructure.cs:37-39`) and calls `Database.GetPendingMigrationsAsync` when the table exists (`:42-45`). The partial test takes the second branch today. `FirstRunOnEmptyDatabase_Should_LogNoErrorFromWebServer` is a separate empty-database boot check, so these two tests are not a duplicate of it.

The remedy holds. Full migrate, then delete the newest history row, leaves the product tables in place and one migration pending for any migration count. The boot test has to insert that row back. A second `MigrateAsync()` would run `Initial.Up()` against objects that already exist. This setup makes a table-exists check let the host finish while the test still expects a wait. It leaves the schema current, which matches the tests' assertions (wait, the pending id in the log, no Error, then HTTP 200). Dropping `AssistantName` as well would make the later read raise 42703 and fail the no-Error assertion. Another squash cannot empty the product schema again, because the setup reads the history table rather than `migrations[^2]`.

No counterexample removes the gap. A second compiled migration would make `migrations[^2]` a real target, and there is only one. `MigrationsHistoryTable` is unset, so the test context and the probe use the default history table.

Independence: different model (raiser claude-opus-5-6, this round grok-4.7). No prior receipt.

ORACLE_RESULT: Done

Status: complete
