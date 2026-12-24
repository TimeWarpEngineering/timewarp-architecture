# Refresh the template development database

Only the template repository consolidates migrations. Keep the baseline in source.
Aspire's web-migrations resource, deployment script generation and integration tests
consume the compiled migration assembly. EF uses its snapshot for subsequent diffs.
Generated apps exclude that directory and own their history from `dev db init` onward.

After changing the template model, stop Aspire and use a clean task worktree.
Move the old baseline outside the compile glob before scaffolding. From the repository root run

```bash
mkdir -p artifacts
backup=$(mktemp -d artifacts/previous-baseline.XXXXXX)
mv source/container-apps/web/platform/postgres/migrations "$backup/"
./bin/dev db init
python3 documentation/developer/guides/split-postgres-baseline.py
./bin/dev build
```

The helper splits seed, index and rollback operations into a partial class to keep the baseline within the source line limit. Commit both parts. Review the new schema and role seeds. The CLI removes EF warning pragmas from
the designer and snapshot before committing. Verify a fresh database and publish
SQL, then commit the replacement directory including the snapshot. On failure keep
the backup and move any incomplete output aside before restoring it.

## Keep data from the 39 migrations before task 668

If `web-migrations` tries `20261223154415_Initial` and fails with
`42P07: relation "agent_links" already exists`, check the volume's history.
The old migrations created the tables. EF sees no row for the replacement.
`web-server` can exit after 180 site settings seed attempts with one missing
migration, leaving ingress unhealthy and `/` timing out. Retrying
`ef-database-update` repeats the collision.

Use this procedure only for the template's dedicated local PostgreSQL 18
`postgres-db`. Generated apps keep their own incremental migrations. A deployed
database with the old history can also fail at `dev deploy migrate`. Check its
history before deploying and plan a separate maintenance window with its owner.
If you can discard local data, a new volume or `./bin/dev db nuke --yes` is
also an option.

### Build both reference scripts

From the repository root with full Git history, the pinned SDK and restored
local tools (`dotnet tool restore`), generate offline SQL in isolated source
copies. Use only these trusted revisions. Run the block in Bash and stop on
any error.

```bash
scripts=$(mktemp -d)
(
  set -eo pipefail
  for name in old initial; do
    rev=62d53eeed
    if [[ $name == old ]]; then rev=62d53eeed^; fi
    mkdir "$scripts/$name"
    git archive "$rev" | tar -x -C "$scripts/$name"
    (
      cd "$scripts/$name"
      projects=source/container-apps/web/projects
      dotnet restore "$projects/web-server"
      dotnet tool run dotnet-ef migrations script --context PostgresDbContext \
        --project "$projects/web-infrastructure" --startup-project "$projects/web-server" \
        -o "$scripts/$name.sql"
    )
  done
)
```

### Rehearse and apply

If Aspire is stopped, start it with `./bin/dev run` in the worktree that owns
the volume. Keep the AppHost and `postgres` running. Stopping the AppHost
normally removes the container. In the dashboard confirm that `web-migrations`
and `web-server` have failed or finished, or stop them there. Disconnect all
other clients and keep exclusive access through verification.

In another terminal with `scripts` set to the directory above, find the running
container by its data volume. Repeat this lookup after every AppHost restart.
The helper authenticates over the local socket using the container's own
`POSTGRES_PASSWORD` inside the container. Never put the value in commands or
logs. Allow create/drop database rights and space for three temporary databases.

```bash
docker ps --filter volume=YOUR_VOLUME --format '{{.ID}} {{.Names}}'
container=YOUR_CONTAINER_ID
helper=documentation/developer/guides/adopt-postgres-baseline.py
python3 "$helper" "$container" "$scripts"
```

Each run prints the path to a fresh custom-format backup under `/var/tmp`
(private directory, file mode 0600). Keep it secure outside repositories.
The helper reads its archive list and requires the exact 39 migration IDs.
If Initial is already recorded, no transition is needed. If the IDs form
an unbroken prefix ending before `20261218005232_AddSiteSettingsAssistantEnabled`,
use the code at `62d53eeed^` to apply the missing migrations in order on
a restored copy first, then on the original with a verified backup. They
also change data. Investigate gaps or unexpected IDs before proceeding.
Never insert missing history by hand.

The helper compares schema dumps against the old reference, restores the
full backup, checks history and row counts, then rehearses the four default
removals and ten PostgreSQL 18 constraint renames in
[the SQL file](postgres-baseline.sql). It compares the result to the fresh
Initial schema (ignoring column order and random dump guards) and requires
the old and Initial references to agree on seeded roles, permissions and
agent scopes. Differences on the restored volume are reported by table and
key for information. The transition preserves administrator edits and deletions.
Never run the SQL file alone.

After a successful rehearsal run the following command. It repeats the checks
before applying the changes and inserting the Initial row in one transaction.
Any SQL error aborts that transaction. Expect 40 history rows and unchanged
application counts. If post-commit checks fail, keep clients stopped and restore.

```bash
python3 "$helper" "$container" "$scripts" --apply
```

Keep the backup from the apply run. Stop the AppHost and restart with `./bin/dev run`. Confirm
`web-migrations` skips Initial, web-server and ingress become healthy, and
`/` returns 200. Check a known record before retiring the backup.

### Restore the pre-transition data

Keep the AppHost and `postgres` running as above. Stop `web-server`,
`web-migrations` and other clients again. Look up the running container by
volume again and reset `container` before restoring. This overwrites changes since the backup and brings
back the startup problem. Use the verified archive from immediately before
the transition on the same volume, before any later migrations. For a
rehearsal use a fresh empty database on that server as the destination instead.

```bash
backup=/var/tmp/REPLACE_WITH_PRINTED_DIRECTORY/before.dump
docker exec -i "$container" sh -ec '
  export PGUSER="${POSTGRES_USER:-postgres}" PGHOST=/var/run/postgresql
  export PGPASSWORD="$POSTGRES_PASSWORD"
  exec pg_restore --clean --if-exists --single-transaction -d postgres-db
' < "$backup"
```

Require exit code zero. Check a known application row and rerun the helper
without `--apply` to verify the old history and schema. Use the pre-consolidation
code to start against that history until the transition succeeds.
