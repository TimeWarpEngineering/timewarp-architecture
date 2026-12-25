# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 7a6b43092652b306f6396b6a5efba76dc5eac03e..0fbb8528d5ab01ec96a7430ed0a1794fb58e961b
- Round: 3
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

Violation, fixed. The resolver read every principal row on each role lookup when a bootstrap administrator was configured. It now resolves the configured ids with one batch lookup per scope. Fix pass 3 only changed it to take the values of the returned map.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/feedback/ef-feedback-store-infrastructure.cs:174

Violation, fixed. A retried feedback save used the already increased version and reported a false conflict. UpdateAsync now keeps the caller's original version across retries, and Feedback_retry_uses_original_version covers it. Not touched in fix pass 3.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/program.cs:327

Violation, fixed. Late-write refusals were misleading. IdentityProblems.AccountMerged is used by the middleware and the credential add paths, with wording that is true for any caller. An HTTP test checks the 409 and the text. Not touched in fix pass 3.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs:163

Violation, fixed. The table test matched column names only. It now selects columns by mapped type and requires every declared column to exist, with negative cases for both. Not touched in fix pass 3.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs:123

Opportunity, fixed. Tests assert the exact permissions kept on grants, filled and kept profile values, removal of A's avatar, a refused late write for each owned row type, and the 409 mapping. Not touched in fix pass 3.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/identity-host/account-merger-application.cs:97

Opportunity, fixed. Step order depended on registration order. IAccountMergeStep.RequiresOriginalRoles marks the agent-link step and AccountMerger sorts by it. Not touched in fix pass 3.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/ef-merge-boundary-infrastructure.cs:41

Opportunity, fixed. EfMergeBoundary.RunAsync translates DbUpdateConcurrencyException to ConcurrencyConflictException. The boundary test remains as Merge_conflicts_are_translated after fix pass 3 split the combined test.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-402/funding/settlement-funding-service.cs:66

Opportunity, fixed. Settlement always resolves the survivor before crediting, with no check for a concrete ledger type. It now reads the survivor by the requested id from the returned map.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/postgres/ef-protected-secret-store-infrastructure.cs:62

Opportunity, fixed. UserChatTargetNames.TryGetOwner sits beside NameFor and replaces the copied numbers. The profile step uses ProfilePreferenceDefaults.DisplayName. Not touched in fix pass 3.

### M10 — Severity: nit — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/persistence/i-principal-store.cs:66

Violation, fixed. The store Design regions say that a merge needs two distinct active human accounts and that AddCredentialAsync refuses a merged owner. The text is still correct after fix pass 3.

### M11 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-identity/persistence/i-principal-store.cs:83

Opportunity, fixed. The successor lookup returned only a set, so a caller with several ids could not tell which survivor belonged to which id, and a second lookup remained. ResolveSuccessorsAsync now returns IReadOnlyDictionary<PrincipalId, PrincipalId> from requested id to survivor, and the recursive query selects the root id with the survivor. SetPrincipalRoles uses it, PrincipalSuccessors is deleted with no references left outside the kanban files, and the audit rule is in the IPrincipalStore Design region. VerifySuccessorsAsync runs on both stores with an A to B to C chain, an account that was never merged, and a duplicate id.

### M12 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/678-carry-everything-over-when-two-accounts-merge/work.md:100

Opportunity, fixed. The recorded results did not cover all of fix pass 2. Fix pass 3 records one invocation with 32 passing groups that includes the settlement, metered gate, both principal store contract, add-existing-passkey, both Entra and account merge test files, plus the resolver and set-roles files. It also records a passing template smoke, a clean build and a passing audit.

## Reviewer summary

Round 3 review of task 678 at 0fbb8528d, covering fix pass 3 (7a6b43092..0fbb8528d, product commit dc9d2d5ef). M11 and M12 are both fixed and I found nothing new, so all 12 findings are closed and the disposition is clean.

**M11:** `ResolveSuccessorsAsync` now returns a map from each requested account id to its final survivor, in the default store implementation and in the Postgres query. An account that was never merged, or is unknown, maps to itself. Duplicate ids are safe on Postgres because the recursive query uses `UNION`. The second lookup, `PrincipalSuccessors`, is deleted and nothing outside the kanban files refers to it. The last-administrator check now uses the same lookup as the role resolver. The audit rule is in the `IPrincipalStore` Design region. Task 693 can now ask once per page, as its card requires.

**M12:** fix pass 3 records one passing run of all eight test files that round 2 asked for, plus the two administrator role test files. It also records a passing template smoke, a clean build and a passing audit.

I ran no build, tests, audit or targeted command. My conclusions come from reading the code and the recorded results. The implementer's restatement matches the task, so there is no misread to record. I added a short review disposition to `## Results` in work.md, left it unstaged, and changed no product files.

Known limits, all stated in the task or results:
- The in-memory stores do not undo earlier steps if a merge fails half way.
- Microsoft 365 link conflicts stay with task 674.
- Only the local database was counted for accounts merged earlier.
