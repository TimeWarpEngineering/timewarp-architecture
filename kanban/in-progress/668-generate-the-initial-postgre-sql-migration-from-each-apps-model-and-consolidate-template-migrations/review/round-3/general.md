# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 51aa08544508b96dbf6aca51c505128900ae7be9..2a676466b8105084a4a326dc792010251171dc1c
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/app-features.cs:38

Violation. The dev CLI treated a freshly generated PostgreSQL app as an app without PostgreSQL, because the feature marker was the migrations folder that generated apps no longer ship. Fixed in d9d99016b: the marker is now the context file, and run, publish, deploy, deploy migrate and add-migration stop without history and name `dev db init`. The round 3 delta does not touch this code.

### M2 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/role-migration-seed-tests.cs:45

Violation. A shipped test compared the first migration with the current role seed, so a normal incremental seed change made it fail for good. Fixed in d9d99016b: the test is deleted, and the pending-model check and role store tests still cover the seed. Unchanged in round 3.

### M3 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-identity/settings/entra-tenant-ids.cs:15

Opportunity. Design regions described deleted migrations and tests as current. Fixed in d9d99016b: every place listed in round 1 is rewritten. Two other mentions are recorded as M6. Unchanged in round 3.

### M4 — Severity: suggestion — Status: fixed

- Location: skills/tw-slice-isolation/SKILL.md:205

Opportunity. Skills told an agent to add an incremental migration before initialization. Fixed in d9d99016b: the skills separate the steps before and after `dev db init`, and add-migration refuses to run without history. Unchanged in round 3.

### M5 — Severity: nit — Status: wontfix

- Location: documentation/developer/guides/split-postgres-baseline.py:1

Opportunity. The baseline refresh depends on a Python script that splits generated EF output on exact text, while the org convention is a C# runfile or a dev verb. Fix: a small runfile, or an audit exception that removes the split. Wontfix rationale: the script is maintainer-only, is excluded from the template pack, raises an error when a marker is missing, and does not affect generated apps.

### M6 — Severity: nit — Status: wontfix

- Location: tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs:6

Opportunity. Two Design regions still mention deleted migrations: ef-payment-state-tests.cs:6 names 'the committed AddPaymentState migration', and source/libraries/timewarp-identity/credentials/credential.cs:42 describes a migration that moves agent-key labels. Fix: say 'the committed migrations' in the first and delete the sentence in the second. Wontfix rationale: comment text only, no behavior or instruction depends on it. Correct it the next time either file is edited.

### M7 — Severity: nit — Status: wontfix

- Location: tools/dev-cli/services/app-features.cs:52

Opportunity. The recorded `dev template-smoke --matrix` run predates the round 1 fixes, which change dev CLI files that ship to generated apps. Now narrower: the template-smoke job passed in PR CI run 51392402281 at 6b9a7e64c, which includes those fixes, so the default variant is covered. Only the flag-off variants have no run. Fix: rerun `dev template-smoke --matrix` and record it. Wontfix rationale: the nightly run covers the matrix, and round 2 found no flag-off compile problem by reading. The round 3 delta touches only a test and a comment in template-only files.

## Reviewer notes

Reviewed the delta ff19ec01d..2a676466b, whose only product commit is 1f0f6dfdf, against the CI failure, the task and the recorded Results. Read the CI log for run 51392402281 and confirmed that one test failed and that it is the one this commit changes. Listed every "init" literal in tracked C#: outside git-new-repo.cs there are only the db init route and two smoke calls, and both exemption strings match them exactly. The local function RunDatabaseCommandAsync always passes `db` first, so the exempted call cannot reach git. A raw git init in either exempted file would still be reported, and the test file's own escaped text does not match the needle. The Design regions in the test and in git-new-repo.cs describe the new rule. Checked why the PR head has no CI run: it conflicts with master only in this task's work.md, and the current branch tip merges cleanly. Checked the product changes on master since the branch point and found only a comment change in a stored settings type, so the baseline migration is not stale. M1-M4 stay fixed, M5-M7 stay wontfix, and M7 is narrower because the default template smoke passed in CI. No new finding. No targeted command was needed, and no gates were run.
