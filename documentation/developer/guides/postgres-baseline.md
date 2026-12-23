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

An existing volume still records the old migration IDs. Point Aspire at a new
development database, or, only after confirming the local data can be discarded,
use `dev db nuke --yes` and restart `dev run`. Never do this for an app or a
shared database. Preserve app history and add incremental migrations there.
