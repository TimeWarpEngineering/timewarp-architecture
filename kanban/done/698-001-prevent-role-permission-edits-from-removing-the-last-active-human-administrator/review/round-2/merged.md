# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 2fd70ed2aede84be11ececcdfc41cb291e889906..ae29b93621cc3e405950c6eb1d5001f5690e1817
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:17

Opportunity. The role page described the old rule: its Design comment placed the last-admin lockout only in SetPrincipalRoles, and the subtitle named only the protected Administrator permissions as a reason for a 409. Fixed: the Design comment now says the server checks for last-admin lockout in both SetRolePermissions and SetPrincipalRoles. The subtitle now says the server rejects edits that remove core permissions from Administrator or leave no active human able to manage accounts (admin.principals.manage). Confirmed in the diff and in evidence/role-detail-page.png.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/admin/roles/set-role-permissions/set-role-permissions-handler-application.cs:5

Opportunity. Five Design regions no longer described the code. Fixed in all five: the SetRolePermissions handler states the lock scope and the last-human 409; admin-lockout-guards covers assignment and role permission changes; in-memory-role-store says edits are serialized through the MemoryMergeBoundary semaphore; principal-write-guard and account-merger say that role definition edits share their lock. Each points to IRoleStore.ExecuteRoleWriteAsync where relevant. I checked the statements against the callers of ExecuteRoleWriteAsync, LockRoleWritesAsync and MemoryMergeBoundary.WriteAsync, and they are accurate.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/698-001-prevent-role-permission-edits-from-removing-the-last-active-human-administrator/work.md:38

Opportunity. The recorded test run did not cover the UpdateRole handler, host resolution of the SetRolePermissions handler, or the merge and role-store changes. Fixed: work.md now records the five requested suites with the command used and passing counts: roles-endpoint-tests 6, set-role-permissions-lockout-tests 3, account-merge-tests 11, ef-role-store-tests 4, in-memory-web-store-contract-tests 15. The counts match the test methods in those files.

## Evidence

- role-detail-page.png

## Reviewer summary

Round 2 review of task 698-001 at ae29b9362. All three round 1 suggestions are fixed, I found nothing new, and the disposition is clean.

The fix pass changed only comments and page copy: five server Design regions, the role page's Design comment and its subtitle. No executable code changed since round 1. I checked each new sentence against the code that takes the lock, and they are accurate. The role page now names both reasons a save can be refused, and the screenshot shows the text in the right place. The test record now covers the five suites round 1 asked for, and its counts match the test methods in those files.

I ran no build, tests or audit. The implementer's record shows a clean build, 39 passing tests across the five added suites, and an audit with 0 failures and 2 warnings. The implementer's restatement matches the task, so there is no misread to record.

I added the review disposition to Results in work.md and left it unstaged for the host. The branch was 5 commits behind its base when I checked, without a fetch.
