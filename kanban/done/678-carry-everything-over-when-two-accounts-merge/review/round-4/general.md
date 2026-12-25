# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 3f03f6a2a26a6d3a91a05e68ee280d7d2c5806ac..97908abc7b97e00aff47aa868d3d170f63bd2c6d
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/admin/principals/effective-roles-resolver-application.cs:44

Violation, fixed. The resolver read every principal row on each role lookup when a bootstrap administrator was configured. It now resolves the configured ids with one batch lookup per scope. Not touched in fix pass 4.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/feedback/ef-feedback-store-infrastructure.cs:174

Violation, fixed. A retried feedback save used the already increased version and reported a false conflict. UpdateAsync keeps the caller's original version across retries, and a test covers it. Not touched in fix pass 4.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/program.cs:327

Violation, fixed. Late-write refusals were misleading. IdentityProblems.AccountMerged is used by the middleware and the credential add paths, and an HTTP test checks the 409 and its text. Not touched in fix pass 4.

### M4 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs:163

Violation, fixed. The table test matched column names only. It selects columns by mapped type and requires every declared column to exist, with negative cases for both. Not touched in fix pass 4.

### M5 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs:123

Opportunity, fixed. Tests assert the exact permissions kept on grants, filled and kept profile values, removal of A's avatar, a refused late write for each owned row type, and the 409 mapping. Not touched in fix pass 4.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/identity-host/account-merger-application.cs:97

Opportunity, fixed. Step order depended on registration order. IAccountMergeStep.RequiresOriginalRoles marks the agent-link step and AccountMerger sorts by it. Not touched in fix pass 4.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/postgres/ef-merge-boundary-infrastructure.cs:41

Opportunity, fixed. EfMergeBoundary.RunAsync translates DbUpdateConcurrencyException to ConcurrencyConflictException, with a boundary test. Not touched in fix pass 4.

### M8 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-402/funding/settlement-funding-service.cs:66

Opportunity, fixed. Settlement always resolves the survivor before crediting, with no check for a concrete ledger type. Not touched in fix pass 4.

### M9 — Severity: nit — Status: fixed

- Location: source/container-apps/web/platform/postgres/ef-protected-secret-store-infrastructure.cs:62

Opportunity, fixed. UserChatTargetNames.TryGetOwner sits beside NameFor and replaces the copied numbers. The profile step uses ProfilePreferenceDefaults.DisplayName. Not touched in fix pass 4.

### M10 — Severity: nit — Status: fixed

- Location: source/libraries/timewarp-identity/persistence/i-principal-store.cs:66

Violation, fixed. The store Design regions say that a merge needs two distinct active human accounts and that AddCredentialAsync refuses a merged owner. Not touched in fix pass 4.

### M11 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-identity/persistence/i-principal-store.cs:83

Opportunity, fixed. ResolveSuccessorsAsync returns a map from each requested id to its survivor, the second lookup PrincipalSuccessors is deleted, and the audit rule is in the IPrincipalStore Design region. Not touched in fix pass 4.

### M12 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/678-carry-everything-over-when-two-accounts-merge/work.md:100

Opportunity, fixed. Fix pass 3 recorded the missing test files, a template smoke, a clean build and a passing audit. Fix pass 4 adds its own record for the four Entra test files it affects.

## Reviewer notes

Reviewed the delta ba9bb3c4a..97908abc7: two AgentHumanLink goldens, the shared Entra challenge fixture, the Entra OIDC round-trip test host, and the work.md record. Compared it with the failed logs of CI run 51792600600.

Goldens: the committed blob ids equal the ones in CI's regenerate diff, so the files are generator output and not hand edits. They follow from HumanPrincipalId losing its read-only mark in AgentHumanLinksModel, which TransferTo needs. The unique open-link index still includes the property.

Test hosts: CI's 19 failures came from SetupOnce in the three EntraChallenge_ classes and the EntraOidcHandlerRoundTrip_ class, where AccountMerger could not be resolved. AddAccountServices registers the stores, one MemoryMergeBoundary shared with IMergeBoundary, RoleMergeStep and AccountMerger, with the same lifetimes as InMemoryIdentityStoresModule. These hosts register no agent-link, profile, credit or chat-key stores, so the role step alone fits them. The other tests that use EntraTicketProcessor build AccountMerger directly and were not failing. No assertion, test or check was weakened, and no product source changed.

Record: the results cover the build, the four affected test files with counts that add up to 19, and the audit. The full integration project was not recorded as rerun, which is acceptable because its other 757 cases passed in the red run and the delta touches only test setup and goldens. CI still has to confirm it on the new commit.

The goal restatement matches the task. Conclusion: no new findings, and M1 to M12 remain fixed.
