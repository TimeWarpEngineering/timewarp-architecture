# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d1cd60687c49b3fd34b6bf7a9a984457ae0d65e3..5d56f0000aa84cfe57c132d934681b00b85fdd74
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: documentation/developer/guides/adopt-postgres-baseline.py:21

Violation. The helper and the guide's restore command (postgres-baseline.md:124-127) cannot log in to any Aspire-created Postgres volume. Trigger (produced): every local volume this guide targets. Aspire sets POSTGRES_INITDB_ARGS=--auth-host=scram-sha-256 --auth-local=scram-sha-256, so the local socket needs a password, but pg() exports only PGUSER and PGHOST. Targeted command, run to check this one suspected bug: `docker exec -i <running aspire postgres container> sh -ec 'export PGUSER=... PGHOST=/var/run/postgresql; exec "$@"' pg psql -XqAtw -d postgres-db -c 'SELECT 1'`. It failed with `fe_sendauth: no password supplied` (exit 2). The same command with PGPASSWORD="$POSTGRES_PASSWORD" returned 1. Impact: the first pg_dump fails, the guide then says 'If socket authentication fails, stop', and the route never works on a real development database. The documented restore fails the same way. The task Notes already used PGPASSWORD from the container's own environment. The recorded smoke used an isolated postgres:18.6 container and does not mention these auth settings. Fix: inside the container shell, export PGPASSWORD="$POSTGRES_PASSWORD" in both pg() and the restore command. The value stays out of the host command line and output. Correct the socket-authentication text in the guide (lines 73-76). Recurrence: repeat the apply, refusal and restore smoke on a container started with Aspire's POSTGRES_HOST_AUTH_METHOD and POSTGRES_INITDB_ARGS values, or on a real Aspire volume copy, and record that in work.md.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: documentation/developer/guides/postgres-baseline.md:71

Violation. The guide says to stop Aspire, find the container with `docker ps -a --filter volume=...`, and 'Start only that container if stopped'. After a normal Aspire stop there is no container to start. Trigger (produced): the AppHost sets no persistent container lifetime (postgres-resources.cs AddPostgresContainer has no WithLifetime), so the container lasts only for the session. On this machine 14 of the 16 aspire-app-host-*-postgres-data volumes have no container in `docker ps -a`. Impact: the operator follows the first step and has no container ID for the helper. The restore section ('Stop all clients again', then docker exec into $container) has the same problem. Fix: keep the AppHost and its postgres resource running, make sure web-server and web-migrations are stopped (in the failure state they already are, or stop them from the dashboard), find the running container by volume, and run the helper. This is what the hand run did. If Aspire is not running, say to start it first. Reword the restore section the same way, and say the container ID must be looked up again after any AppHost restart. Recurrence: follow the guide's own steps from a stopped AppHost once and record it in work.md.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/developer/guides/adopt-postgres-baseline.py:80

Opportunity. verify_seeds stops the route when any seeded role, permission or agent-scope row is not byte-identical to a fresh Initial, so it treats legitimate user data as a mismatch. Trigger (produced by a supported feature): an administrator edits a seeded role or its permissions. The app ships update-role, delete-role, set-role-permissions and set-role-agent-scopes. The Design region of product-role-seed-application.cs says 'UpdateRole can edit seeded names and descriptions', and ef-role-store-infrastructure.cs says child-only changes bump the role's Version, while the seed has Version 0. So even adding a permission fails the check. Impact: a database with exactly the data this task is meant to keep is refused with 'Seed mismatch in identity.roles', no row is named, and the only way forward is to undo the customization. Fix: compare seeds between the two references (old and initial), which proves that the migrations' seed results agree. For the target, report differing seeded rows by table and key as information, and continue, because the exact 39-ID history already proves the seed migrations ran. Update the guide sentence at lines 98-99. Recurrence: add an edited seeded role to the scratch smoke.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/developer/guides/adopt-postgres-baseline.py:100

Opportunity. One refusal message covers every history mismatch, and it gives the wrong next step when Initial is already recorded. Trigger (produced): rerunning the helper after a successful --apply (40 rows), or running it on a volume created from Initial (1 row). Both print 'Last migration: 20261223154415_Initial. Check history and run missing migrations through 20261218005232_AddSiteSettingsAssistantEnabled at 62d53eeed^ first.' Impact: the operator is told to run the old migration code against a database that is already current. On a fresh Initial volume that gives the reverse table collision. Fix: when INITIAL is in ids, stop with a message that Initial is already recorded and no transition is needed. Keep the current message for a history that is a strict prefix of the 39, and for gaps or unknown IDs say to investigate, as the guide does. Recurrence: include the rerun-after-apply case in the recorded smoke.

## Reviewer summary

Round 1 reviewed 5d56f0000 against the task and the implementer restatement. The restatement matches the task, so no misread was recorded. The transition logic is sound: exact 39-ID history check, strict comparison with the old schema, full restore rehearsal, and one transaction for the SQL plus the Initial row. The delivered route still cannot run on the databases it was written for, so four findings are open: 2 bugs and 2 suggestions.

M1: the helper and the restore command connect over the container's socket without a password. Every Aspire-created volume requires a password there. I ran the helper's exact connection setup with a read-only SELECT 1 on a running Aspire Postgres container. It failed with "fe_sendauth: no password supplied", and it succeeded once PGPASSWORD was set from the container's own environment. The recorded smoke used an isolated postgres:18.6 container, and work.md does not mention Aspire's authentication settings, so it missed this.

M2: the guide says to stop Aspire and then start the stopped container. Aspire normally removes that container; 14 of the 16 Aspire Postgres volumes on this machine have none.

M3: the seed check refuses a database whose seeded roles were edited through the app's own role administration.

M4: a database that already has Initial is told to run the old migrations.

I ran no build, test or audit gates and relied on the recorded results. I did not run the helper itself or change any database. No product or kitchen file was edited. The review disposition is not in ## Results yet because findings are still open.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
