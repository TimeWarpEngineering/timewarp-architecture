# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6d78a6007c7cf4230d0865f0e533ad2e31c83f3d..2fd70ed2aede84be11ececcdfc41cb291e889906
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:17

Opportunity. The role page still describes the old rule. Its Design comment says "last-admin lockout is SetPrincipalRoles (server), not this page", which this change makes false. The visible subtitle (lines 298-300) names only the protected Administrator permissions as a reason for a 409. Trigger (produced): an administrator unticks admin.principals.manage on Operator while Operator is the only role giving an active human that permission, then saves. Impact: the save is refused for a reason the page never mentions, and the next maintainer reads a wrong statement about where the rule lives. Fix: correct the Design sentence, and add to the subtitle that a role edit cannot remove principal management from the last active human who has it. The Principals page got the matching text in task 698. Recurrence: none proposed; this is page copy.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/admin/roles/set-role-permissions/set-role-permissions-handler-application.cs:5

Opportunity. Several Design regions no longer describe the code, and in this repo those regions are the intent source. (1) This handler's Purpose and Design list only the protected-core check; they omit the last-administrator check and the shared lock around the read, the decision and the save. (2) admin-lockout-guards-application.cs describes last-admin only as demoting a person, not as removing the permission from a role. (3) in-memory-role-store-application.cs says "concurrent edits of one role are a Postgres concern", which is now false because ExecuteRoleWriteAsync serializes them in memory. (4) principal-write-guard-infrastructure.cs and account-merger-application.cs do not say that role-definition writes also use the principal_roles table lock and the merge semaphore. Trigger: a maintainer reads these regions before changing a role write, for example in task 704. Impact: they can miss that a role write must run inside ExecuteRoleWriteAsync, and reopen the race. Fix: update those regions with one or two sentences each. Recurrence: the rule already stated in i-role-store-application.cs is the single home; the other regions can point to it.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/698-001-prevent-role-permission-edits-from-removing-the-last-active-human-administrator/work.md:24

Opportunity. The recorded test run does not cover all the changed paths. Only delegated-rights-guard-tests.cs and ef-principal-role-store-tests.cs are recorded. Neither calls the UpdateRole handler, which now runs inside ExecuteRoleWriteAsync. Neither resolves SetRolePermissions.Handler, with its three new constructor dependencies, from the real host container. MemoryMergeBoundary.WriteAsync and the InMemoryRoleStore constructor also changed, and no merge or role-store suite is recorded. Trigger: a registration or transaction fault in those paths would not show in the recorded run. Impact: the record does not support the claim that details and scope edits work under the new lock. Fix: run these existing suites with ./bin/dev test and record the results: tests/container-apps/web/web-server-integration-tests/features/admin/roles/roles-endpoint-tests.cs, set-role-permissions-lockout-tests.cs in the same folder, and tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs, ef-role-store-tests.cs and in-memory-web-store-contract-tests.cs. Recurrence: CI runs the wider suites; the record should name the ones that exercise the change.

## Reviewer summary

Round 1 review of task 698-001 at 2fd70ed2a. The behavior is right, and I found no bugs. Three suggestions are open: stale role page text, stale Design regions, and a test record that does not cover all the changed paths.

The reported lockout is closed. SetRolePermissions now returns 409 when removing admin.principals.manage from a role would leave no active human who can manage accounts. The check uses effective roles, so bootstrap administrators count. The check and the save share one lock with SetPrincipalRoles: the merge semaphore in memory, and the principal_roles table lock in PostgreSQL. Competing role edits conflict on that same lock. I found no lock-order inversion with assignments or account merges, and retries reload state inside the transaction. The race test would fail without the shared lock, because the reassignment would then return 200 instead of 409.

The implementer's restatement matches the task, so there is no misread to record. I ran no build, tests or audit; this review rests on the diff, the surrounding code and the record in work.md. That record shows a clean build, 9 and 16 passing tests in two files, and an audit with 0 failures. No product or kitchen files were changed.

Not raised as a finding: DeleteRole does not take the new lock. Only custom roles can be deleted, and they are never effective roles, so it cannot cause this lockout.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
