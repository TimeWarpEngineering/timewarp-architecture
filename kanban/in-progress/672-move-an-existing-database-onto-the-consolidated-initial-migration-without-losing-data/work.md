## Goal (implementer restatement)

Move an existing database onto the consolidated Initial migration without losing data

- Update `documentation/developer/guides/postgres-baseline.md` with the symptom, the data-preserving route, and the restore procedure. Replace the text that presents a new database or `dev db nuke` as the only choices. This is the minimum deliverable.
- Whether a `dev db` command performs the route is the implementer's design choice. Size it to our own repositories and machines, not to outside users. Record the choice and the reason in `work.md`.
- Never mark a database as up to date on trust. Record `Initial` only after the last old migration, `20261218005232_AddSiteSettingsAssistantEnabled`, is confirmed in the history and the schema is shown to match one built from `Initial`.
- A database that stopped at an earlier migration is either brought to the last old migration first or refused with a message that names the last migration it has and the next step. It is never just marked as applied. The old migrations also changed data, so matching the schema by hand is not enough. Their source is at `62d53eeed^`, under `source/container-apps/web/platform/postgres/migrations/`.
- Any schema difference outside the known set in Notes stops the route and is reported.
- The schema changes and the history row go in one transaction. Any error rolls back all of it.
- A verified backup comes first. The backup is outside every repository and readable only by its owner.
- No credentials in output, files or command arguments.
- The restore procedure is accurate, and a full restore including data is tested on a scratch database. The hand run restored only the schema.
- Decide between a documented procedure and a `dev db` command; record why in `work.md`
- Handle or clearly refuse a database that stopped before the last old migration
- Prove the route on a scratch database built from the old migrations, with data in it
- Prove that a database with an unknown schema difference is refused and left unchanged
- Test a full restore, including data, on a scratch database
- Update `documentation/developer/guides/postgres-baseline.md`
- Check whether any deployed environment was built from the old migrations; record the answer

## Session

Task 672 in the claimed worktree. Use a documented procedure with a maintainer helper because this is a one-time transition between two template revisions. Generated apps own their histories and have no use for a shipped dev command.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-24T14:47:18Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3000dbff-0c12-4057-99d3-f789055274de, max-turns 120, artifacts verdict.json — 2026-12-24T14:50:49Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-24T14:59:58Z

## Deployment check

Yes. Tasks [317](../../done/317-deploy-target-aca-neon-free-tier-azure-container-apps-with-neon-postgres/task.md) and [393](../../done/393-dev-deploy-migrate-builds-missing-migrations-bundle/task.md) record a live ACA deployment and migration on Neon on 2026-10-21, with Neon kept through ACA teardown. That predates the final old migration. GitHub deployment records cover Pages only. The current existence and history of that Neon database remain unverified. Inspect history before deploying again. No deployed database was accessed.

## Results

The template PostgreSQL guide now covers the 42P07 startup failure and a data-preserving transition for local PostgreSQL 18 volumes. A maintainer helper verifies a private backup by restoring it, checks the full old history and schema, and rehearses the known changes against a fresh Initial reference. Applying the changes and recording Initial share one transaction. The guide keeps Aspire PostgreSQL running for both adoption and restore. Both commands use the container password internally. Reference seeds must agree, and the helper reports administrator customizations by key and preserves them.

### How to validate

- `./bin/dev build` passed with 0 errors and 0 warnings. No Jaribu files changed or cover the maintainer scripts.
- Smoke — generate old.sql and initial.sql with the guide's EF commands at `62d53eeed^` and `62d53eeed`. On isolated Docker postgres:18.6 load old.sql into postgres-db. Insert a data_protection.keys row with FriendlyName 672-test and Xml <test/>. Run `python3 documentation/developer/guides/adopt-postgres-baseline.py "$container" "$scripts" --apply`.
- Expect — passed. 39 IDs became 40, 21 application table counts stayed unchanged, the test row survived, and schema and seed checks passed. The custom archive was mode 0600.
- Refusal — repeated with public.unexpected added, then with the final ID removed. Both failed as expected, naming the table or 20261217143926_AddAgentLinkDelegationGrant and the next step. Plain dump hashes excluding randomized restrict tokens stayed identical across each refusal.
- Restore — deleted the test row after applying, then ran the guide's `pg_restore --clean --if-exists --single-transaction`. The original dump hash, 39 IDs and exact test row returned. The helper without --apply passed again.
- `ganda repo audit --fix` passed with 44 checks, zero failures and one unrelated warning about task 663.

### Round 1 fixes (M1–M4)

- `./bin/dev build` passed with 0 errors and 0 warnings. No Jaribu test file covers the maintainer helper or was changed or named.
- Smoke — from a stopped task AppHost, ran `Postgres__UseDataVolume=false aspire start --isolated --non-interactive` with the task AppHost project for a disposable volume. Stopped web-server via Aspire, confirmed both it and web-migrations were Finished, and found the running container with `docker ps --filter volume=...`. PostgreSQL 18.6 used scram-sha-256 for both host and local connections. Set aside the fresh database and loaded old.sql into empty postgres-db. Changed one seeded role description to edited-672 and bumped Version to 1.
- Expect — adding public.unexpected blocked apply with 39 IDs intact. After dropping it, `python3 documentation/developer/guides/adopt-postgres-baseline.py "$container" "$scripts" --apply` reported identity.roles and the edited key, preserved the edit and all 21 table counts, and recorded 40 IDs. Backup mode was 0600. Repeating --apply reported Initial already recorded and left 40 IDs.
- Restore — changed descriptions again, ran the guide's exact docker exec pg_restore command, and confirmed edited-672, Version 1 and 39 IDs returned. Rehearsal passed. Removing the last ID gave the last remaining migration and old-code instructions. Then removing the first ID gave investigation guidance. Both refusals preserved the edit and history counts. Stopped the isolated AppHost.

- `ganda repo audit --fix` passed 44 checks with zero failures and one unrelated task 663 warning.

### Review disposition

- Outcome: clean. Two rounds, effort 2, roster `general`.
- Final counts: bug 2 fixed (M1, M2), suggestion 2 fixed (M3, M4), 0 open, 0 wontfix.
- Round 2 reviewed the fix delta by reading it with the recorded results above. It raised no new findings and ran no gates.
- Trail: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
