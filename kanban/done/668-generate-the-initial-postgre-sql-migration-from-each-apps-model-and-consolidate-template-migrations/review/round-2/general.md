# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ee2fd6b2db02628182d4d75f19aa70ed21d84ce7..ff19ec01d9b5f69b9e2accf5df401540ced5ae35
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/app-features.cs:38

Violation. The dev CLI treated a freshly generated PostgreSQL app as an app without PostgreSQL, because the feature marker was the migrations folder that generated apps no longer ship. Fixed: the marker is now postgres-db-context-infrastructure.cs, which only the postgres and web flags remove. DeployRunner derives hasDatabase from the feature. RequireMigrationHistory stops run, publish, deploy, deploy migrate and add-migration and names `dev db init`. Open and deprovision are correctly not gated. The Covers test helper now matches the directory itself, and a new test covers PostgreSQL present without history. The skip text and the tw-deploy skill are updated.

### M2 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/role-migration-seed-tests.cs:45

Violation. A shipped test compared the first migration with the current role seed, so a normal incremental seed change made it fail for good. Fixed: the test file is deleted, and the Design region of product-role-seed-application.cs no longer names it. Coverage remains: HasPendingModelChanges in ef-pending-migrations-probe-tests.cs compares the snapshot with the seeded model, ef-role-store-tests.cs:78 checks migrated role ids against RoleIds.All, and in-memory-role-store-tests.cs checks the seed list.

### M3 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-identity/settings/entra-tenant-ids.cs:15

Opportunity. Design regions described deleted migrations and tests as current. Fixed: every place listed in round 1 is rewritten, and the two missing notes (HasData seeding in postgres-db-context-infrastructure.cs, pragma removal in db-add-migration-command.cs) are added. Two mentions that round 1 did not list are recorded as M6.

### M4 — Severity: suggestion — Status: fixed

- Location: skills/tw-slice-isolation/SKILL.md:205

Opportunity. Skills told an agent to add an incremental migration before initialization. Fixed: tw-slice-isolation and tw-aggregate-pattern now separate the steps before and after `dev db init`. DbAddMigrationCommand refuses without history, and DbInitCommand calls ScaffoldAsync directly, so the order is enforced in code.

### M5 — Severity: nit — Status: wontfix

- Location: documentation/developer/guides/split-postgres-baseline.py:1

Opportunity. The baseline refresh depends on a Python script that splits generated EF output on exact text, while the org convention is a C# runfile or a dev verb. Fix: a small runfile, or an audit exception that removes the split. Wontfix rationale: the script is maintainer-only, is excluded from the template pack, raises an error when a marker is missing, and does not affect generated apps.

### M6 — Severity: nit — Status: wontfix

- Location: tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs:6

Opportunity. Two Design regions still mention deleted migrations. Trigger (produced): the consolidation removed the files. ef-payment-state-tests.cs:6 says 'the committed AddPaymentState migration', and source/libraries/timewarp-identity/credentials/credential.cs:42 says 'the postgres migration moves every agent-key Label into Nickname'. Impact: a reader looks for a migration that no longer exists. Fix: say 'the committed migrations' in the first and delete the sentence about earlier rows in the second. Recurrence: none proposed. Wontfix rationale: comment text only, no behavior or instruction depends on it, and it does not justify another fix pass. Correct it the next time either file is edited.

### M7 — Severity: nit — Status: wontfix

- Location: tools/dev-cli/services/app-features.cs:52

Opportunity. The recorded `dev template-smoke --matrix` run predates the round 1 fixes, and the Round 1 fixes record lists no smoke run, although the fixes change dev CLI files that ship to generated apps. Trigger (produced): commit d9d99016b. Impact: the fixed CLI has no recorded build in a generated app, including the variants without web or postgres. Fix: rerun `dev template-smoke --matrix` and record it. Recurrence: PR CI already runs the default variant. Wontfix rationale: PR CI covers the default variant and the nightly run covers the flag-off matrix. By reading, app-features.cs uses nothing from db-ef.cs, which flag-off apps exclude, and the smoke flow runs init before add-migration. The recorded build, the targeted tests and the command checks in a checkout without history cover the new behavior.

## Reviewer notes

Reviewed the fix delta 0bfb0ad5f..ff19ec01d against M1-M5, the task and the recorded Results. Traced the new marker through template.json, the history check through run, publish, deploy, deploy migrate, add-migration and init, and the preflight scopes to confirm that open and deprovision are not blocked. Checked that init still works on an empty directory, that the documented template baseline refresh still works with the new refusal, and that app-features.cs has no dependency on files excluded from flag-off apps. Confirmed that deleting role-migration-seed-tests.cs left the seed covered by other tests. Searched for the names of all deleted migrations and tests, which found the leftovers in M6. Compared the skill changes with the CLI behavior. M1-M4 are fixed. M5 stays wontfix, and M6 and M7 are new nits recorded as wontfix. The implementer restatement matches the task. No targeted command was needed, and no gates were run.
