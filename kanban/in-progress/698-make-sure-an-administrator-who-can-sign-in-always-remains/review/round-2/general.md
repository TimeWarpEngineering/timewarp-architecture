# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 288f7fe882cd30be53970448d7d95a4ebe531abf..0edf932eaa3f66af16a3180b9e374284eaf7d4e6
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/admin/principals/i-principal-role-store-application.cs:37

Opportunity. TrySetRoleIdsAsync had a default body that threw NotSupportedException, so a store could miss the atomic lockout protection without a compile error. Fixed: the default body and the Design sentence about test doubles are gone, so the compiler requires the member. The four read-only doubles (two in effective-roles-resolver-tests.cs, one in role-resolution-failure-tests.cs, and NoOpPrincipalRoleStore) now return false explicitly.

### M2 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/698-make-sure-an-administrator-who-can-sign-in-always-remains/work.md:23

Opportunity. The confirmed lockout through role permission edits had no follow-up task. Fixed: 698-001 is in to-do and linked from work.md. Its checklist asks for a handler test of the sequence, a check through AdminLockoutGuards, serialization with role assignments and competing permission edits on both stores, and concurrency tests.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs:113

Opportunity. No test ran the new guard with a bootstrap administrator or with another role that grants admin.principals.manage. Fixed: three handler cases cover a bootstrap human with no stored roles beside the target, a sole bootstrap administrator clearing stored roles, and an active human whose Operator role grants the permission. Each expects 200 and empty stored roles for the target. By reading the guard, each would return 409 if the rule it covers were dropped.

### M4 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/698-make-sure-an-administrator-who-can-sign-in-always-remains/work.md:49

Opportunity. The recorded test runs left out suites that exercise the changed code. Fixed: How to validate now records passing results with test counts for all six missing files (delegated-rights-guard, set-role-permissions, effective-roles-resolver, account-merge, entra-ticket-processor-link, add-existing-passkey). It also records ef-principal-role-store, entra-ticket-processor-bootstrap and role-resolution-failure. The reviewer did not re-run them.

### M5 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalsPage.razor:76

Opportunity. The page copy stated the old last-administrator rule. Fixed: it now says you cannot remove the last active human who can manage principals, and that agents and inactive accounts do not count. This matches LastAdministratorConflict and shows correctly in the screenshot.

## Reviewer notes

Reviewed the fix delta a83382ccd..0edf932ea against the five round 1 findings, the task and the goal restatement, and re-read the guard, both stores and the in-memory merge boundary that the new tests rely on.

The store contract change is complete: both product stores implement TrySetRoleIdsAsync, and all four test doubles decline it explicitly. The new handler tests reach CanReplaceRolesAsync through the real handler and resolver. A search of tracked files outside kanban found no other text stating the old rule.

The fix pass changed no locking or guard logic, so the round 1 conclusions on concurrency still stand. TryClaimFirstAdministratorAsync is still unchanged. The recorded results now cover the affected suites. The restatement matches the task, so no misread was recorded.

Screenshot: the Principals title matches the content. The new rule sits in the introduction above the search box and list, is readable, and agrees with the server's 409 message.

Conclusion: M1 to M5 are fixed, with no new findings.
