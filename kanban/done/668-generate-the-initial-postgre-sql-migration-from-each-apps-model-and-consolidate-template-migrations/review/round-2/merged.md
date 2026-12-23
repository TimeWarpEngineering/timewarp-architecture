# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ee2fd6b2db02628182d4d75f19aa70ed21d84ce7..ff19ec01d9b5f69b9e2accf5df401540ced5ae35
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
| nit | 0 | 0 | 3 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/app-features.cs:38

Violation. The dev CLI treated a freshly generated PostgreSQL app as an app without PostgreSQL, because the feature marker was the migrations folder that generated apps no longer ship. Fixed: the marker is now postgres-db-context-infrastructure.cs, which only the postgres and web flags remove. DeployRunner derives hasDatabase from the feature. RequireMigrationHistory stops run, publish, deploy, deploy migrate and add-migration and names `dev db init`. Open and deprovision are correctly not gated. The Covers test helper now matches the directory itself, and a new test covers PostgreSQL present without history. The skip text and the tw-deploy skill are updated.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/role-migration-seed-tests.cs:45

Violation. A shipped test compared the first migration with the current role seed, so a normal incremental seed change made it fail for good. Fixed: the test file is deleted, and the Design region of product-role-seed-application.cs no longer names it. Coverage remains: HasPendingModelChanges in ef-pending-migrations-probe-tests.cs compares the snapshot with the seeded model, ef-role-store-tests.cs:78 checks migrated role ids against RoleIds.All, and in-memory-role-store-tests.cs checks the seed list.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/settings/entra-tenant-ids.cs:15

Opportunity. Design regions described deleted migrations and tests as current. Fixed: every place listed in round 1 is rewritten, and the two missing notes (HasData seeding in postgres-db-context-infrastructure.cs, pragma removal in db-add-migration-command.cs) are added. Two mentions that round 1 did not list are recorded as M6.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-slice-isolation/SKILL.md:205

Opportunity. Skills told an agent to add an incremental migration before initialization. Fixed: tw-slice-isolation and tw-aggregate-pattern now separate the steps before and after `dev db init`. DbAddMigrationCommand refuses without history, and DbInitCommand calls ScaffoldAsync directly, so the order is enforced in code.

### M5 — Severity: nit — Status: wontfix

- Axis: general
- Location: documentation/developer/guides/split-postgres-baseline.py:1

Opportunity. The baseline refresh depends on a Python script that splits generated EF output on exact text, while the org convention is a C# runfile or a dev verb. Fix: a small runfile, or an audit exception that removes the split. Wontfix rationale: the script is maintainer-only, is excluded from the template pack, raises an error when a marker is missing, and does not affect generated apps.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs:6

Opportunity. Two Design regions still mention deleted migrations. Trigger (produced): the consolidation removed the files. ef-payment-state-tests.cs:6 says 'the committed AddPaymentState migration', and source/libraries/timewarp-identity/credentials/credential.cs:42 says 'the postgres migration moves every agent-key Label into Nickname'. Impact: a reader looks for a migration that no longer exists. Fix: say 'the committed migrations' in the first and delete the sentence about earlier rows in the second. Recurrence: none proposed. Wontfix rationale: comment text only, no behavior or instruction depends on it, and it does not justify another fix pass. Correct it the next time either file is edited.

### M7 — Severity: nit — Status: wontfix

- Axis: general
- Location: tools/dev-cli/services/app-features.cs:52

Opportunity. The recorded `dev template-smoke --matrix` run predates the round 1 fixes, and the Round 1 fixes record lists no smoke run, although the fixes change dev CLI files that ship to generated apps. Trigger (produced): commit d9d99016b. Impact: the fixed CLI has no recorded build in a generated app, including the variants without web or postgres. Fix: rerun `dev template-smoke --matrix` and record it. Recurrence: PR CI already runs the default variant. Wontfix rationale: PR CI covers the default variant and the nightly run covers the flag-off matrix. By reading, app-features.cs uses nothing from db-ef.cs, which flag-off apps exclude, and the smoke flow runs init before add-migration. The recorded build, the targeted tests and the command checks in a checkout without history cover the new behavior.

## Reviewer summary

Round 2 review of task 668 at ff19ec01d, covering the fix commit d9d99016b. All four open findings from round 1 are fixed, and no finding is open.

M1: PostgreSQL detection now uses the context file, which only `--postgres false` or `--web false` removes. `dev run`, `dev publish`, `dev deploy`, `dev deploy migrate` and `dev db add-migration` stop on a fresh PostgreSQL app and name `dev db init`. The test helper gap that hid the bug is closed.

M2: the test tied to the first migration is gone. The pending-model check and the role store tests still cover the seed.

M3 and M4: the listed Design regions and skills now match the code, and `add-migration` refuses to run without history, so the order is enforced in code.

I recorded two new nits as wontfix. M6: two comments still mention deleted migrations. M7: `dev template-smoke` was not rerun after the fixes, although they change dev CLI files that ship to generated apps. PR CI runs the default variant, but the flag-off variants wait for the nightly matrix. That is the one remaining risk, and I found no flag-off compile problem by reading.

I ran no build, test or audit commands and relied on the recorded Results. The implementer's restatement matches the task, so there is no misread to record. I updated the review section of `work.md` with the disposition, accepted-exceptions (M5, M6, M7).
