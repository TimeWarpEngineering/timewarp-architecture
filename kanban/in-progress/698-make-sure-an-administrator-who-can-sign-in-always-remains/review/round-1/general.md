# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e1c32c5ed0cbf392269ad6f2d3a56d4d7f5a49db..288f7fe882cd30be53970448d7d95a4ebe531abf
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/container-apps/web/features/admin/principals/i-principal-role-store-application.cs:37

Opportunity. TrySetRoleIdsAsync is a default interface method that throws NotSupportedException. The Design region says the default exists for read-only test doubles. Trigger (produced): any IPrincipalRoleStore that omits the method, as four test doubles do today (two in effective-roles-resolver-tests.cs, one in role-resolution-failure-tests.cs, and NoOpPrincipalRoleStore). It compiles, then fails only when SetPrincipalRoles is called. Impact: a store in a generated app can miss the atomic lockout protection with no compile error, and the product contract is shaped by tests. Fix: remove the default body so the member is required, implement it in the four doubles, and delete the 'Read-only test doubles fail closed by default' sentence. Recurrence: the compiler then enforces it.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/698-make-sure-an-administrator-who-can-sign-in-always-remains/work.md:23

Opportunity. The notes confirm that editing role permissions can still cause the same lockout and call it a follow-up, but no task is named, and I found none in to-do or in-progress. I confirmed the path by reading the code. AdminLockoutGuards.ProtectedCoreConflict protects only the Administrator role, and the SetRolePermissions handler makes no last-administrator check. Trigger (produced through the admin pages): grant Operator admin.roles.manage and admin.principals.manage, move the sole administrator to Operator, then remove admin.principals.manage from Operator. Impact: nobody can manage accounts, and the known gap is lost once this card closes. Fix: create the follow-up with `ganda kanban create`. State that the check and the role-permission write must be serialized with role assignments, and record the task id in work.md. The task only asked for the answer to be recorded, so the code fix does not belong here. Recurrence: that task should add a handler test for this sequence.

### M3 — Severity: suggestion — Status: open

- Location: tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs:160

Opportunity. The task requires that configured bootstrap administrators and other roles granting admin.principals.manage keep counting, and Results says bootstrap administrators, including merged successors, are preserved. No test runs CanReplaceRolesAsync or the handler with either. DemoteAsync always uses empty BootstrapAdministratorOptions and the seeded role permissions, and the existing bootstrap tests stop at EffectiveRolesResolver. Trigger: a later edit that counts only stored Administrator rows, or drops the bootstrap union in the simulated result. Impact: every current test would still pass while the required rule is broken. Fix: add handler cases for (1) demoting a stored administrator beside an active bootstrap human with no stored role, expect 200; (2) clearing the stored roles of a sole administrator who is a bootstrap id, expect 200; (3) demoting an administrator beside an active human whose Operator role grants admin.principals.manage, expect 200. Recurrence: these tests.

### M4 — Severity: suggestion — Status: open

- Location: kanban/in-progress/698-make-sure-an-administrator-who-can-sign-in-always-remains/work.md:35

Opportunity. The recorded test runs do not cover all the changed code, although the checklist says the affected suites pass. Results lists only ef-principal-role-store-tests.cs and principals-authorization-list-set-roles-tests.cs. These also call the changed handler, guard or stores and are not recorded: delegated-rights-guard-tests.cs, set-role-permissions-tests.cs, effective-roles-resolver-tests.cs, account-merge-tests.cs, entra-ticket-processor-link-tests.cs and add-existing-passkey-tests.cs. The last two assert the last-administrator 409 through the handler, and account-merge-tests covers merges, which now contend with the new locks. Fix: run those files with `./bin/dev test` and record each result under How to validate. The reviewer did not run them, because gates belong to the implementer.

### M5 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalsPage.razor:76

Opportunity. The page copy still states the old rule: 'Removing the last principal who can manage principals is rejected (409 last-admin)'. Trigger (produced): an administrator sees an agent or an inactive account holding Administrator beside the only active human, and tries to demote that human. Impact: the page suggests another principal is enough, but the server refuses, and its message now says 'last active human'. Fix: say that removing the last active human who can manage principals is rejected, and that agents and inactive accounts do not count. Recurrence: none needed beyond matching the copy to LastAdministratorConflict.

## Reviewer notes

Reviewed the full product and test diff against the task, the implementer's restatement and the RR-authz-01 challenge, along with PrincipalWriteGuard, PostgresSave, MemoryMergeBoundary, RoleMergeStep, EffectiveRolesResolver, DelegatedRightsGuard, the SetRolePermissions and DeleteRole handlers, dependency registration, the test doubles and the existing handler tests.

Correctness: FindSoleAdministratorAsync counts active humans only and still uses effective roles plus role permissions. A target that is not the sole administrator is allowed, and the sole administrator is refused only when the simulated result loses the permission. On Postgres, the target row share lock and then the SHARE ROW EXCLUSIVE table lock are held until commit, and later statements under READ COMMITTED see the earlier writer. A merge writes roles before it retires the source account, so it either commits before the check or waits for it, and the lock order shows no cycle. PostgresSave checks a lost commit before replaying. In memory, the check only reads, so it does not re-enter the lock, and dependency injection supplies the shared singleton boundary. TryClaimFirstAdministratorAsync is unchanged.

Tests: the agent, quarantined-human, memory-race and Postgres-race cases match the checklist. The race test forces both reads before either write when there is no serialization, and work.md records all four failing before the fix. No check was silenced or weakened.

Conclusion: no correctness bug found. Four suggestions and one nit are open: a required interface member, an unfiled follow-up, missing bootstrap and other-role tests, a thin test record, and stale page copy. The restatement matches the task, so there is no misread.
