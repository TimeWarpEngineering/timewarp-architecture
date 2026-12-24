# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5d56f0000aa84cfe57c132d934681b00b85fdd74..48fcf10663b63780bf9b7ce1d91f3fce994f2cea
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: documentation/developer/guides/adopt-postgres-baseline.py:21

Violation. The helper and the guide's restore command could not log in to Aspire-created Postgres volumes, because Aspire requires scram-sha-256 on the local socket and no password was set. Fixed: pg() (lines 22-23) and the restore command (postgres-baseline.md:136) export PGPASSWORD from the container's own POSTGRES_PASSWORD inside the container shell, so the value never reaches the host command line or output. The guide's authentication text is corrected. work.md records apply, refusal and restore on an Aspire-started PostgreSQL 18.6 container with scram-sha-256 for host and local connections.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: documentation/developer/guides/postgres-baseline.md:71

Violation. The guide told the operator to stop Aspire and then start the stopped container, which Aspire normally removes. Fixed: the guide now starts Aspire if it is stopped, keeps the AppHost and postgres running, confirms web-migrations and web-server are failed, finished or stopped, and finds the running container with docker ps by volume. It says to repeat the lookup after every AppHost restart. The restore section follows the same steps. work.md records a run from a stopped AppHost.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/developer/guides/adopt-postgres-baseline.py:79

Opportunity. The seed check refused databases whose seeded roles an administrator had edited. Fixed: verify_seeds now requires the old and Initial references to agree, then prints differing rows of seeded roles by table and key and continues. The keys match the primary keys in the Initial migration. The guide text is updated. work.md records an edited seeded role (description and Version 1) that was reported, kept through apply, and returned by the restore.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/developer/guides/adopt-postgres-baseline.py:98

Opportunity. One refusal message covered every history mismatch and gave the wrong next step when Initial was already recorded. Fixed: check_history says no transition is needed when Initial is present, gives the last migration and the 62d53eeed^ instruction for an unbroken prefix, and says to investigate gaps or unexpected IDs. The guide matches. work.md records a repeated apply, a missing last ID and a missing first ID.

## Reviewer summary

Round 2 reviewed the fix delta 5d56f0000..48fcf1066: the adoption helper, the guide and work.md. All four round 1 findings are fixed, there are no new findings, and the disposition is clean.

M1: the helper and the documented restore command now set PGPASSWORD from the container's own environment, inside the container. M2: the guide keeps the AppHost and postgres running and looks up the running container by its volume. M3: seeds are compared between the two reference databases, and administrator edits on the real database are reported by key and kept. M4: "Initial already recorded", "stopped at an earlier migration" and "gap or unknown IDs" each get their own message.

The recorded results cover the fixes. The implementer started from a stopped AppHost and used an Aspire-created PostgreSQL 18.6 container with scram-sha-256 authentication. That run covered apply, a repeated apply, the refusals, and a full restore with an edited seeded role. It used `aspire start --isolated` with a disposable volume, not `./bin/dev run` on a long-lived named volume.

I checked by reading the code and the record. I ran no build, test, audit or database command. The implementer's restatement matches the task, so there is no misread to record. I added the review disposition to ## Results in work.md and left it unstaged; no product file was changed.

Follow-up outside this change: whether the Neon database from the October ACA deployment still exists, and which migrations it has, is unverified. Check its history before the next `dev deploy migrate`.
