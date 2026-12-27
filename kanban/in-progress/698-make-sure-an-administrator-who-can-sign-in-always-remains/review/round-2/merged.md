# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 288f7fe882cd30be53970448d7d95a4ebe531abf..0edf932eaa3f66af16a3180b9e374284eaf7d4e6
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/admin/principals/i-principal-role-store-application.cs:37

Opportunity. TrySetRoleIdsAsync had a default body that threw NotSupportedException, so a store could miss the atomic lockout protection without a compile error. Fixed: the default body and the Design sentence about test doubles are gone, so the compiler requires the member. The four read-only doubles (two in effective-roles-resolver-tests.cs, one in role-resolution-failure-tests.cs, and NoOpPrincipalRoleStore) now return false explicitly.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/698-make-sure-an-administrator-who-can-sign-in-always-remains/work.md:23

Opportunity. The confirmed lockout through role permission edits had no follow-up task. Fixed: 698-001 is in to-do and linked from work.md. Its checklist asks for a handler test of the sequence, a check through AdminLockoutGuards, serialization with role assignments and competing permission edits on both stores, and concurrency tests.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs:113

Opportunity. No test ran the new guard with a bootstrap administrator or with another role that grants admin.principals.manage. Fixed: three handler cases cover a bootstrap human with no stored roles beside the target, a sole bootstrap administrator clearing stored roles, and an active human whose Operator role grants the permission. Each expects 200 and empty stored roles for the target. By reading the guard, each would return 409 if the rule it covers were dropped.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/698-make-sure-an-administrator-who-can-sign-in-always-remains/work.md:49

Opportunity. The recorded test runs left out suites that exercise the changed code. Fixed: How to validate now records passing results with test counts for all six missing files (delegated-rights-guard, set-role-permissions, effective-roles-resolver, account-merge, entra-ticket-processor-link, add-existing-passkey). It also records ef-principal-role-store, entra-ticket-processor-bootstrap and role-resolution-failure. The reviewer did not re-run them.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalsPage.razor:76

Opportunity. The page copy stated the old last-administrator rule. Fixed: it now says you cannot remove the last active human who can manage principals, and that agents and inactive accounts do not count. This matches LastAdministratorConflict and shows correctly in the screenshot.

## Evidence

- principals-page.png

## Reviewer summary

Round 2 review of task 698 at 0edf932ea. All five round 1 findings are fixed, and I found no new problems in the fix pass, so the review is clean.

- M1: every role store must now implement the conditional write. The throwing default is gone, and the four test doubles decline the write explicitly.
- M2: follow-up task 698-001 now covers the lockout that role permission edits can still cause.
- M3: three new handler tests cover the bootstrap-administrator and other-role rules.
- M4: the six suites I said were missing are now recorded as passing.
- M5: the Principals page now says the last active human who can manage principals cannot be removed, and that agents and inactive accounts do not count. I checked this in the screenshot.

I ran no build, tests or audit. This review reads the fix diff, the surrounding code and the implementer's recorded results: build with 0 warnings and 0 errors, nine test files passed, audit with 0 failures and one warning. The goal restatement matches the task, so there is no misread to record. I added the review disposition to Results in work.md and left it unstaged for the host.

Remaining risk: until 698-001 is done, an administrator can still cause the lockout by removing admin.principals.manage from the role that the last administrator holds.
