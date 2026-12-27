# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 2fd70ed2aede84be11ececcdfc41cb291e889906..ae29b93621cc3e405950c6eb1d5001f5690e1817
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:17

Opportunity. The role page described the old rule: its Design comment placed the last-admin lockout only in SetPrincipalRoles, and the subtitle named only the protected Administrator permissions as a reason for a 409. Fixed: the Design comment now says the server checks for last-admin lockout in both SetRolePermissions and SetPrincipalRoles. The subtitle now says the server rejects edits that remove core permissions from Administrator or leave no active human able to manage accounts (admin.principals.manage). Confirmed in the diff and in evidence/role-detail-page.png.

### M2 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/admin/roles/set-role-permissions/set-role-permissions-handler-application.cs:5

Opportunity. Five Design regions no longer described the code. Fixed in all five: the SetRolePermissions handler states the lock scope and the last-human 409; admin-lockout-guards covers assignment and role permission changes; in-memory-role-store says edits are serialized through the MemoryMergeBoundary semaphore; principal-write-guard and account-merger say that role definition edits share their lock. Each points to IRoleStore.ExecuteRoleWriteAsync where relevant. I checked the statements against the callers of ExecuteRoleWriteAsync, LockRoleWritesAsync and MemoryMergeBoundary.WriteAsync, and they are accurate.

### M3 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/698-001-prevent-role-permission-edits-from-removing-the-last-active-human-administrator/work.md:38

Opportunity. The recorded test run did not cover the UpdateRole handler, host resolution of the SetRolePermissions handler, or the merge and role-store changes. Fixed: work.md now records the five requested suites with the command used and passing counts: roles-endpoint-tests 6, set-role-permissions-lockout-tests 3, account-merge-tests 11, ef-role-store-tests 4, in-memory-web-store-contract-tests 15. The counts match the test methods in those files.

## Reviewer notes

Reviewed the fix delta from 2fd70ed2a to ae29b9362: six source files, plus the updated work.md record and the new evidence. The source changes are limited to Design and Purpose text and the role page subtitle, so round 1's conclusions about the guard logic and locking still hold.

Design regions: I compared each new statement with the code. SetRolePermissions, UpdateRole and SetRoleAgentScopes all run inside ExecuteRoleWriteAsync. In PostgreSQL that method and TrySetRoleIdsAsync both take the principal_roles table lock. In memory both go through the MemoryMergeBoundary semaphore that merges also use. The text is accurate.

Page: on the Administrator role page the title, breadcrumb and section heading match the content. The subtitle sits directly under the breadcrumb, reads clearly and names both causes of a refused save. The core admin permissions appear checked and disabled, which agrees with the text. A search found no test that asserts the old wording.

Record: the five suites requested in M3 are listed with their command and counts, and the build and audit were rerun after the fixes.

Conclusion: M1, M2 and M3 are fixed and there are no new findings. No targeted command was needed to check a suspected bug.
