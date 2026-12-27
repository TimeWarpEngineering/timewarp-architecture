# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e1c32c5ed0cbf392269ad6f2d3a56d4d7f5a49db..288f7fe882cd30be53970448d7d95a4ebe531abf
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 4 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/admin/principals/i-principal-role-store-application.cs:37

Opportunity. TrySetRoleIdsAsync is a default interface method that throws NotSupportedException. The Design region says the default exists for read-only test doubles. Trigger (produced): any IPrincipalRoleStore that omits the method, as four test doubles do today (two in effective-roles-resolver-tests.cs, one in role-resolution-failure-tests.cs, and NoOpPrincipalRoleStore). It compiles, then fails only when SetPrincipalRoles is called. Impact: a store in a generated app can miss the atomic lockout protection with no compile error, and the product contract is shaped by tests. Fix: remove the default body so the member is required, implement it in the four doubles, and delete the 'Read-only test doubles fail closed by default' sentence. Recurrence: the compiler then enforces it.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/698-make-sure-an-administrator-who-can-sign-in-always-remains/work.md:23

Opportunity. The notes confirm that editing role permissions can still cause the same lockout and call it a follow-up, but no task is named, and I found none in to-do or in-progress. I confirmed the path by reading the code. AdminLockoutGuards.ProtectedCoreConflict protects only the Administrator role, and the SetRolePermissions handler makes no last-administrator check. Trigger (produced through the admin pages): grant Operator admin.roles.manage and admin.principals.manage, move the sole administrator to Operator, then remove admin.principals.manage from Operator. Impact: nobody can manage accounts, and the known gap is lost once this card closes. Fix: create the follow-up with `ganda kanban create`. State that the check and the role-permission write must be serialized with role assignments, and record the task id in work.md. The task only asked for the answer to be recorded, so the code fix does not belong here. Recurrence: that task should add a handler test for this sequence.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs:160

Opportunity. The task requires that configured bootstrap administrators and other roles granting admin.principals.manage keep counting, and Results says bootstrap administrators, including merged successors, are preserved. No test runs CanReplaceRolesAsync or the handler with either. DemoteAsync always uses empty BootstrapAdministratorOptions and the seeded role permissions, and the existing bootstrap tests stop at EffectiveRolesResolver. Trigger: a later edit that counts only stored Administrator rows, or drops the bootstrap union in the simulated result. Impact: every current test would still pass while the required rule is broken. Fix: add handler cases for (1) demoting a stored administrator beside an active bootstrap human with no stored role, expect 200; (2) clearing the stored roles of a sole administrator who is a bootstrap id, expect 200; (3) demoting an administrator beside an active human whose Operator role grants admin.principals.manage, expect 200. Recurrence: these tests.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/698-make-sure-an-administrator-who-can-sign-in-always-remains/work.md:35

Opportunity. The recorded test runs do not cover all the changed code, although the checklist says the affected suites pass. Results lists only ef-principal-role-store-tests.cs and principals-authorization-list-set-roles-tests.cs. These also call the changed handler, guard or stores and are not recorded: delegated-rights-guard-tests.cs, set-role-permissions-tests.cs, effective-roles-resolver-tests.cs, account-merge-tests.cs, entra-ticket-processor-link-tests.cs and add-existing-passkey-tests.cs. The last two assert the last-administrator 409 through the handler, and account-merge-tests covers merges, which now contend with the new locks. Fix: run those files with `./bin/dev test` and record each result under How to validate. The reviewer did not run them, because gates belong to the implementer.

### M5 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalsPage.razor:76

Opportunity. The page copy still states the old rule: 'Removing the last principal who can manage principals is rejected (409 last-admin)'. Trigger (produced): an administrator sees an agent or an inactive account holding Administrator beside the only active human, and tries to demote that human. Impact: the page suggests another principal is enough, but the server refuses, and its message now says 'last active human'. Fix: say that removing the last active human who can manage principals is rejected, and that agents and inactive accounts do not count. Recurrence: none needed beyond matching the copy to LastAdministratorConflict.

## Reviewer summary

Round 1 review of task 698 at 288f7fe88. The core fix is correct, and I found no bug in it. Five smaller findings are open, so this asks for a fix pass.

What holds:
- **Who counts:** only active humans whose effective roles grant admin.principals.manage count, so agents, quarantined accounts and merged accounts no longer do.
- **Check and write together:** Postgres runs the check and the replacement in one transaction. It takes a share lock on the target account, then a table lock on principal_roles that blocks other role writers. The in-memory store runs both under the merge lock. I traced demotion against demotion, demotion against account merge, retry after a lost commit, and the first-administrator claim. I found no way to reach zero administrators and no deadlock.
- **First-administrator claim:** TryClaimFirstAdministratorAsync is unchanged, as the task required.
- **Goal restatement:** it matches the task, so there is no misread to record.

Open findings:
- **M1:** the new store method has a default body that throws, added only to spare the test doubles.
- **M2:** the confirmed lockout through role permissions has no follow-up task.
- **M3:** the bootstrap-administrator and other-role rules have no test through the new guard.
- **M4:** the recorded test runs leave out several suites that exercise the changed code.
- **M5:** the Principals page still describes the old rule.

I ran no build, tests or audit; this review reads the diff, the surrounding code and the recorded results. I wrote no files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
