# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5d56f0000aa84cfe57c132d934681b00b85fdd74..48fcf10663b63780bf9b7ce1d91f3fce994f2cea
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: documentation/developer/guides/adopt-postgres-baseline.py:21

Violation. The helper and the guide's restore command could not log in to Aspire-created Postgres volumes, because Aspire requires scram-sha-256 on the local socket and no password was set. Fixed: pg() (lines 22-23) and the restore command (postgres-baseline.md:136) export PGPASSWORD from the container's own POSTGRES_PASSWORD inside the container shell, so the value never reaches the host command line or output. The guide's authentication text is corrected. work.md records apply, refusal and restore on an Aspire-started PostgreSQL 18.6 container with scram-sha-256 for host and local connections.

### M2 — Severity: bug — Status: fixed

- Location: documentation/developer/guides/postgres-baseline.md:71

Violation. The guide told the operator to stop Aspire and then start the stopped container, which Aspire normally removes. Fixed: the guide now starts Aspire if it is stopped, keeps the AppHost and postgres running, confirms web-migrations and web-server are failed, finished or stopped, and finds the running container with docker ps by volume. It says to repeat the lookup after every AppHost restart. The restore section follows the same steps. work.md records a run from a stopped AppHost.

### M3 — Severity: suggestion — Status: fixed

- Location: documentation/developer/guides/adopt-postgres-baseline.py:79

Opportunity. The seed check refused databases whose seeded roles an administrator had edited. Fixed: verify_seeds now requires the old and Initial references to agree, then prints differing rows of seeded roles by table and key and continues. The keys match the primary keys in the Initial migration. The guide text is updated. work.md records an edited seeded role (description and Version 1) that was reported, kept through apply, and returned by the restore.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/developer/guides/adopt-postgres-baseline.py:98

Opportunity. One refusal message covered every history mismatch and gave the wrong next step when Initial was already recorded. Fixed: check_history says no transition is needed when Initial is present, gives the last migration and the 62d53eeed^ instruction for an unbroken prefix, and says to investigate gaps or unexpected IDs. The guide matches. work.md records a repeated apply, a missing last ID and a missing first ID.

## Reviewer notes

Reviewed the fix delta 5d56f0000..48fcf1066 in adopt-postgres-baseline.py, postgres-baseline.md and work.md against the task, the implementer restatement and round 1's findings. Read the whole helper and guide again, and checked the facts they rely on: the AppHost sets no persistent container lifetime, Postgres:UseDataVolume=false is a real setting, the resource names in the guide match the AppHost constants, and the seed keys match the primary keys in the Initial migration. The refusal order is sound: Initial already recorded, wrong old script, exact match, unbroken prefix, then gaps. The apply path still checks schema, history and row counts again before one transaction that holds the SQL and the Initial row. No credential reaches host arguments or output. The recorded results cover each fix on an Aspire-started container. The restatement matches the task, so no misread was recorded. M1 to M4 are fixed and there are no new findings. No gates or targeted commands were run against a database.
