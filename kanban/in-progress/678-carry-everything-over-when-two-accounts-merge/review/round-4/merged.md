# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 3f03f6a2a26a6d3a91a05e68ee280d7d2c5806ac..97908abc7b97e00aff47aa868d3d170f63bd2c6d
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 6 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/admin/principals/effective-roles-resolver-application.cs:44

Violation, fixed. The resolver read every principal row on each role lookup when a bootstrap administrator was configured. It now resolves the configured ids with one batch lookup per scope. Not touched in fix pass 4.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/feedback/ef-feedback-store-infrastructure.cs:174

Violation, fixed. A retried feedback save used the already increased version and reported a false conflict. UpdateAsync keeps the caller's original version across retries, and a test covers it. Not touched in fix pass 4.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/program.cs:327

Violation, fixed. Late-write refusals were misleading. IdentityProblems.AccountMerged is used by the middleware and the credential add paths, and an HTTP test checks the 409 and its text. Not touched in fix pass 4.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs:163

Violation, fixed. The table test matched column names only. It selects columns by mapped type and requires every declared column to exist, with negative cases for both. Not touched in fix pass 4.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs:123

Opportunity, fixed. Tests assert the exact permissions kept on grants, filled and kept profile values, removal of A's avatar, a refused late write for each owned row type, and the 409 mapping. Not touched in fix pass 4.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/identity-host/account-merger-application.cs:97

Opportunity, fixed. Step order depended on registration order. IAccountMergeStep.RequiresOriginalRoles marks the agent-link step and AccountMerger sorts by it. Not touched in fix pass 4.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/ef-merge-boundary-infrastructure.cs:41

Opportunity, fixed. EfMergeBoundary.RunAsync translates DbUpdateConcurrencyException to ConcurrencyConflictException, with a boundary test. Not touched in fix pass 4.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-402/funding/settlement-funding-service.cs:66

Opportunity, fixed. Settlement always resolves the survivor before crediting, with no check for a concrete ledger type. Not touched in fix pass 4.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/ef-protected-secret-store-infrastructure.cs:62

Opportunity, fixed. UserChatTargetNames.TryGetOwner sits beside NameFor and replaces the copied numbers. The profile step uses ProfilePreferenceDefaults.DisplayName. Not touched in fix pass 4.

### M10 — Severity: nit — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/persistence/i-principal-store.cs:66

Violation, fixed. The store Design regions say that a merge needs two distinct active human accounts and that AddCredentialAsync refuses a merged owner. Not touched in fix pass 4.

### M11 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/persistence/i-principal-store.cs:83

Opportunity, fixed. ResolveSuccessorsAsync returns a map from each requested id to its survivor, the second lookup PrincipalSuccessors is deleted, and the audit rule is in the IPrincipalStore Design region. Not touched in fix pass 4.

### M12 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/678-carry-everything-over-when-two-accounts-merge/work.md:100

Opportunity, fixed. Fix pass 3 recorded the missing test files, a template smoke, a clean build and a passing audit. Fix pass 4 adds its own record for the four Entra test files it affects.

## Reviewer summary

Round 4 review of task 678 at 97908abc7, covering CI fix pass 4 (ba9bb3c4a..97908abc7, product commit 49602fcdc). I found nothing new. All 12 earlier findings stay fixed and the disposition is clean.

The delta answers the red CI run 51792600600, which had two causes. No product source under source/ changed.

Stale goldens: the ci (fast) job passed all 16 test projects, then failed the generated files check on the two AgentHumanLink goldens. The committed files now have the same git blob ids that CI's own regeneration produced (8552315 and fa3ad61), so the drift is gone. The new text follows from the model change that lets a merge move an open link to the surviving person. The property gained a private setter, and its explicit EF mapping line is no longer generated. The unique index still names the column.

Missing test registration: the ci (integration) job failed 19 of 776 cases in web-server-integration-tests. The log shows the hosts could not resolve AccountMerger, and the failures came from the setup of the three Entra challenge classes and the OIDC round-trip class. Both isolated hosts now share one helper that registers the stores, the merge boundary, the role step and AccountMerger. No assertion was loosened or removed.

I ran no build, tests, audit or targeted test command. I read the code, the recorded results and the CI log. The implementer records a clean build, those 19 cases passing (7, 7, 4 and 1), and a passing audit. The full integration project was not recorded as rerun after the fix, but its other 757 cases passed in the red run and only test setup and goldens changed since.

The implementer's restatement matches the task, so there is no misread to record. I updated the review disposition in work.md and left it unstaged.

Follow-up: PR 895 showed no checks for the new commit when I looked, so CI still has to run and go green before the merge.
