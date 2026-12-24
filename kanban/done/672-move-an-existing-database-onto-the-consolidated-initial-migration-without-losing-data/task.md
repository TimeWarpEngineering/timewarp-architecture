# Move an existing database onto the consolidated Initial migration without losing data

## Description

Task 668 (PR #890, commit `62d53eeed`) replaced the template's 39 PostgreSQL migrations with one,
`20261223154415_Initial`. A database built from the old migrations already has the tables but has no
`Initial` row in `__EFMigrationsHistory`. EF treats `Initial` as pending, tries to create the tables
again, and the app does not start.

`documentation/developer/guides/postgres-baseline.md` offers only a new database or
`dev db nuke --yes`. Both lose the data. This task delivers a supported route that keeps it. The
route was done by hand on twe-002 on 2026-12-24 and worked (Notes).

### How to recognize it

- `web-migrations` is `FailedToStart`. Its log says `Applying migration '20261223154415_Initial'.`,
  then `42P07: relation "agent_links" already exists`.
- `web-server` is `Finished` with exit code 1, about three minutes after it starts. Its log says
  `Site settings seed gave up after 180 attempts: the database is missing 1 migration(s) this
  web-server was compiled with (20261223154415_Initial).`
- `ingress` is `Running` but `Unhealthy`, and `/` times out.

The `web-server` message suggests running `ef-database-update`. That fails with the same 42P07.

## Propagation

template-only

The consolidation is in this repository only. Generated apps own their migration history.

## Requirements

- Update `documentation/developer/guides/postgres-baseline.md` with the symptom, the
  data-preserving route, and the restore procedure. Replace the text that presents a new database or
  `dev db nuke` as the only choices. This is the minimum deliverable.
- Whether a `dev db` command performs the route is the implementer's design choice. Size it to our
  own repositories and machines, not to outside users. Record the choice and the reason in
  `work.md`.
- Never mark a database as up to date on trust. Record `Initial` only after the last old migration,
  `20261218005232_AddSiteSettingsAssistantEnabled`, is confirmed in the history and the schema is
  shown to match one built from `Initial`.
- A database that stopped at an earlier migration is either brought to the last old migration first
  or refused with a message that names the last migration it has and the next step. It is never just
  marked as applied. The old migrations also changed data, so matching the schema by hand is not
  enough. Their source is at `62d53eeed^`, under
  `source/container-apps/web/platform/postgres/migrations/`.
- Any schema difference outside the known set in Notes stops the route and is reported.
- The schema changes and the history row go in one transaction. Any error rolls back all of it.
- A verified backup comes first. The backup is outside every repository and readable only by its owner.
- No credentials in output, files or command arguments.
- The restore procedure is accurate, and a full restore including data is tested on a scratch
  database. The hand run restored only the schema.

## Checklist

- [x] Decide between a documented procedure and a `dev db` command; record why in `work.md`
- [x] Handle or clearly refuse a database that stopped before the last old migration
- [x] Prove the route on a scratch database built from the old migrations, with data in it
- [x] Prove that a database with an unknown schema difference is refused and left unchanged
- [x] Test a full restore, including data, on a scratch database
- [x] Update `documentation/developer/guides/postgres-baseline.md`
- [x] Check whether any deployed environment was built from the old migrations; record the answer

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-24)

## Notes

### The route that worked (twe-002, 2026-12-24)

1. Back up with `pg_dump -Fc`; check that the file is not empty and `pg_restore --list` reads it.
2. Read `__EFMigrationsHistory`; confirm all 39 old migrations, the last being
   `20261218005232_AddSiteSettingsAssistantEnabled`.
3. Generate the SQL for `Initial` with `dotnet-ef migrations script` and apply it to a separate
   scratch database on the same server.
4. Compare the two databases through the PostgreSQL catalogs: schemas, extensions, tables, columns
   (type, nullability, default, collation, identity), constraints, indexes, sequences. Ignore column
   order. Compare the seeded roles, role permissions and role agent scopes too.
5. Rehearse the SQL that closes the differences on a schema-only restore of the backup in the
   scratch database, and compare again. The result was identical to `Initial`.
6. Drop the scratch database.
7. Record the row count of every application table, run the transaction below with
   `ON_ERROR_STOP=1`, then confirm 40 history rows and unchanged row counts.
8. Start the app. `web-migrations` reported "No migrations were applied. The database is already up
   to date.", `web-server` and `ingress` became healthy, and `/` returned 200.

`docker exec` with the container's own `POSTGRES_USER` and `POSTGRES_PASSWORD` variables kept the
credentials out of the host's command line. The container name changes on every AppHost start, so
find the container by its data volume.

### The differences and the SQL

Four column defaults remained from old `AddColumn` calls. Ten `NOT NULL` constraints kept the names
they had before their columns were renamed (PostgreSQL 18 stores these as named constraints).
Nothing else differed.

**This SQL fits only a database that had reached the last old migration.** On any other database it
fails or hides missing changes.

```sql
BEGIN;
ALTER TABLE feedback.feedback_items ALTER COLUMN "FeedbackStatus" DROP DEFAULT;
ALTER TABLE feedback.feedback_items ALTER COLUMN "LastActivityAt" DROP DEFAULT;
ALTER TABLE identity.credentials ALTER COLUMN "RegisteredAuthenticatorAttachment" DROP DEFAULT;
ALTER TABLE identity.site_settings ALTER COLUMN "AssistantName" DROP DEFAULT;

ALTER TABLE agent_links.agent_links RENAME CONSTRAINT "agent_links_Status_not_null" TO "agent_links_AgentHumanLinkStatus_not_null";
ALTER TABLE feedback.feedback_activity RENAME CONSTRAINT "feedback_activity_Kind_not_null" TO "feedback_activity_FeedbackActivityKind_not_null";
ALTER TABLE feedback.feedback_items RENAME CONSTRAINT "feedback_items_Kind_not_null" TO "feedback_items_FeedbackKind_not_null";
ALTER TABLE feedback.feedback_items RENAME CONSTRAINT "feedback_items_Severity_not_null" TO "feedback_items_FeedbackSeverity_not_null";
ALTER TABLE feedback.feedback_items RENAME CONSTRAINT "feedback_items_Status_not_null" TO "feedback_items_FeedbackStatus_not_null";
ALTER TABLE identity.credentials RENAME CONSTRAINT "credentials_RegisteredAttachment_not_null" TO "credentials_RegisteredAuthenticatorAttachment_not_null";
ALTER TABLE identity.credentials RENAME CONSTRAINT "credentials_Type_not_null" TO "credentials_CredentialType_not_null";
ALTER TABLE identity.principals RENAME CONSTRAINT "principals_Kind_not_null" TO "principals_PrincipalKind_not_null";
ALTER TABLE identity.site_settings RENAME CONSTRAINT "site_settings_EntraAcceptedTenantIds_not_null" TO "site_settings_EntraAcceptedTenants_not_null";
ALTER TABLE identity.site_settings RENAME CONSTRAINT "site_settings_XaiByokMode_not_null" TO "site_settings_AiByokMode_not_null";

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261223154415_Initial', '11.0.1');
COMMIT;
```

### Restore starting point

Stop `web-server` first. This overwrites the current data and returns the database to its state
before the route, so the startup failure comes back. The data restore is not tested yet.

```bash
docker exec -i <postgres-container> sh -c 'PGPASSWORD="$POSTGRES_PASSWORD" pg_restore -h 127.0.0.1 -U "${POSTGRES_USER:-postgres}" -d postgres-db --clean --if-exists --single-transaction' < <backup-file>
```

### Unknown

- Whether any deployed environment was built from the old migrations. If one was,
  `dev deploy migrate` would fail there the same way. The repository does not show whether one exists.
- Which migration the development databases on other machines and in older worktree volumes reached.
