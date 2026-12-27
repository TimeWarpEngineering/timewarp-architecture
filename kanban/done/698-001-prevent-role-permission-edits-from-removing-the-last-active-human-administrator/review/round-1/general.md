# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6d78a6007c7cf4230d0865f0e533ad2e31c83f3d..2fd70ed2aede84be11ececcdfc41cb291e889906
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:17

Opportunity. The role page still describes the old rule. Its Design comment says "last-admin lockout is SetPrincipalRoles (server), not this page", which this change makes false. The visible subtitle (lines 298-300) names only the protected Administrator permissions as a reason for a 409. Trigger (produced): an administrator unticks admin.principals.manage on Operator while Operator is the only role giving an active human that permission, then saves. Impact: the save is refused for a reason the page never mentions, and the next maintainer reads a wrong statement about where the rule lives. Fix: correct the Design sentence, and add to the subtitle that a role edit cannot remove principal management from the last active human who has it. The Principals page got the matching text in task 698. Recurrence: none proposed; this is page copy.

### M2 — Severity: suggestion — Status: open

- Location: source/container-apps/web/features/admin/roles/set-role-permissions/set-role-permissions-handler-application.cs:5

Opportunity. Several Design regions no longer describe the code, and in this repo those regions are the intent source. (1) This handler's Purpose and Design list only the protected-core check; they omit the last-administrator check and the shared lock around the read, the decision and the save. (2) admin-lockout-guards-application.cs describes last-admin only as demoting a person, not as removing the permission from a role. (3) in-memory-role-store-application.cs says "concurrent edits of one role are a Postgres concern", which is now false because ExecuteRoleWriteAsync serializes them in memory. (4) principal-write-guard-infrastructure.cs and account-merger-application.cs do not say that role-definition writes also use the principal_roles table lock and the merge semaphore. Trigger: a maintainer reads these regions before changing a role write, for example in task 704. Impact: they can miss that a role write must run inside ExecuteRoleWriteAsync, and reopen the race. Fix: update those regions with one or two sentences each. Recurrence: the rule already stated in i-role-store-application.cs is the single home; the other regions can point to it.

### M3 — Severity: suggestion — Status: open

- Location: kanban/in-progress/698-001-prevent-role-permission-edits-from-removing-the-last-active-human-administrator/work.md:24

Opportunity. The recorded test run does not cover all the changed paths. Only delegated-rights-guard-tests.cs and ef-principal-role-store-tests.cs are recorded. Neither calls the UpdateRole handler, which now runs inside ExecuteRoleWriteAsync. Neither resolves SetRolePermissions.Handler, with its three new constructor dependencies, from the real host container. MemoryMergeBoundary.WriteAsync and the InMemoryRoleStore constructor also changed, and no merge or role-store suite is recorded. Trigger: a registration or transaction fault in those paths would not show in the recorded run. Impact: the record does not support the claim that details and scope edits work under the new lock. Fix: run these existing suites with ./bin/dev test and record the results: tests/container-apps/web/web-server-integration-tests/features/admin/roles/roles-endpoint-tests.cs, set-role-permissions-lockout-tests.cs in the same folder, and tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs, ef-role-store-tests.cs and in-memory-web-store-contract-tests.cs. Recurrence: CI runs the wider suites; the record should name the ones that exercise the change.

## Reviewer notes

Reviewed the full source and test diff against the task and the implementer's restatement, which match. Also read the code it reaches: both role stores, both principal-role stores, PrincipalWriteGuard, PostgresSave, MemoryMergeBoundary, EffectiveRolesResolver, DelegatedRightsGuard, RoleMergeStep, DeleteRole, the module registrations and the role pages.

Guard logic: CanReplacePermissionsAsync returns early when the edit keeps admin.principals.manage or the role never granted it. Otherwise it looks for an active human who has the permission through another effective role, and refuses only when the edit affects an active human and no such person exists. Agents and inactive accounts do not count. Bootstrap administrators do.

Serialization: in PostgreSQL both writers take SHARE ROW EXCLUSIVE on identity.principal_roles before reading, under READ COMMITTED, so the second writer sees the first one's commit. That lock conflicts with itself, so competing role edits are serialized too. Role edits take no principal row locks, so I found no lock-order inversion with assignments or merges. In memory both stores resolve the same MemoryMergeBoundary singleton from the container, and nothing inside the callback takes the semaphore again.

Tests: the sequential test reproduces the reported sequence and checks that the grants are intact after the 409. The race test runs on both stores and depends on the lock to pass. Two gaps are acceptable: the refused removal is asserted only in memory, and two competing permission edits have no test of their own.

Conclusion: no correctness defect found. Three suggestions are open, on role page text, Design regions and the test record. No targeted command was run to check a suspected bug.
