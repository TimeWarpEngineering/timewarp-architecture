# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ef19d0b6d350dffa2b7fdf7133cab8ba816394e4..7a6b43092652b306f6396b6a5efba76dc5eac03e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/admin/principals/effective-roles-resolver-application.cs:44

Violation, fixed. The resolver read every principal row on each role lookup when a bootstrap administrator was configured. It now calls IPrincipalStore.ResolveSuccessorsAsync once per scope, which is one recursive query on Postgres. Bootstrap_lookup_uses_one_batch_without_listing_accounts checks for a single lookup across repeated calls.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/feedback/ef-feedback-store-infrastructure.cs:174

Violation, fixed. A retried feedback save used the already increased version and reported a false conflict. UpdateAsync now captures the version before the guard and sets it as the original value after each Attach. AggregateDbContext computes the next version from that original value, so a replay is correct. Feedback_retry_uses_original_version fails the first save and expects success on the second.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/program.cs:327

Violation, fixed. Late-write refusals were misleading. IdentityProblems.AccountMerged is now used by the middleware and by the passkey, agent key and Microsoft 365 credential add paths, and its wording is true for any caller. An HTTP test saves roles on a retired account and checks the 409 and the text.

### M4 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs:163

Violation, fixed. The table test matched column names only. It now selects columns by mapped type (PrincipalId, nullable PrincipalId, ProfileId) and requires every declared column to exist. Negative cases cover an undeclared account column under another name and a declared column that is missing.

### M5 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs:123

Opportunity, fixed. Tests now assert the exact permissions kept on a grant of all permissions from A and on a mixed grant on B. They also cover filled and kept profile values, removal of A's avatar, a refused late write for each owned row type, and the 409 mapping.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/identity-host/account-merger-application.cs:97

Opportunity, fixed. Step order depended on registration order. IAccountMergeStep.RequiresOriginalRoles now marks the agent-link step and AccountMerger sorts by it. The Postgres merge test uses the registered steps and passes them in reverse order.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/postgres/ef-merge-boundary-infrastructure.cs:41

Opportunity, fixed. EfMergeBoundary.RunAsync translates DbUpdateConcurrencyException to ConcurrencyConflictException, which both callers already answer as contention. A boundary test covers it.

### M8 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-402/funding/settlement-funding-service.cs:66

Opportunity, fixed. The check for InMemoryCreditLedger is gone, and settlement always resolves the survivor before crediting. The EF ledger uses the recursive query and no longer loads every merged row. The duplicate lookup that remains is recorded in M11.

### M9 — Severity: nit — Status: fixed

- Location: source/container-apps/web/platform/postgres/ef-protected-secret-store-infrastructure.cs:62

Opportunity, fixed. UserChatTargetNames.TryGetOwner sits beside NameFor and replaces the copied numbers, with a round-trip assertion. The profile step uses ProfilePreferenceDefaults.DisplayName.

### M10 — Severity: nit — Status: fixed

- Location: source/libraries/timewarp-identity/persistence/i-principal-store.cs:62

Violation, fixed. Both store Design regions now say that a merge needs two distinct active human accounts and that AddCredentialAsync refuses a merged owner. The broken resolver sentence is repaired.

### M11 — Severity: suggestion — Status: open

- Location: source/libraries/timewarp-identity/persistence/i-principal-store.cs:79

Opportunity. The successor lookup cannot serve a list of ids, and there are two of them. ResolveSuccessorsAsync returns HashSet<PrincipalId>, so with several ids the caller cannot tell which survivor belongs to which id. Task 678 asks for one lookup that takes a list of ids in one query, for task 693 to use. Trigger (produced): the card for task 693 says to use this lookup, not to write a second one, and to ask once per page. Its principal list and feedback activity need the survivor of each recorded id. Impact: 693 must either query once per row or change a public interface in a shipped package. The SQL already carries the root id and then drops it. PrincipalSuccessors.Resolve also remains as a second host lookup with one product caller (set-principal-roles-handler-application.cs:143). It returns a set too, and its Design region still holds the audit rule that the task wants on the lookup. Fix: return IReadOnlyDictionary<PrincipalId, PrincipalId> from requested id to survivor, and select chain.root with chain.id in the recursive query. Use the lookup in SetPrincipalRoles, delete PrincipalSuccessors, and move the audit rule to the IPrincipalStore Design region, which does not mention the lookup today. Recurrence: extend the batch test to assert the survivor for each id, including an id that was never merged and an A to B to C chain, on both stores.

### M12 — Severity: suggestion — Status: open

- Location: kanban/in-progress/678-carry-everything-over-when-two-accounts-merge/work.md:83

Opportunity. The recorded results do not cover all of the fix pass. Fix pass 2 lists three test files. It also changed settlement-funding-service.cs in the shipped timewarp-402 library, the redirect in ef-credit-ledger-infrastructure.cs, the credential add path in entra-account-linker-application.cs, and the passkey and agent key add handlers. The settlement, passkey and Entra test files were last recorded before those edits. The template smoke is also from before the fix pass, although these files ship in the template. Trigger (produced): this commit. Impact: the changed settlement path has no recorded passing run. I traced settlement-funding-service-tests.cs against the new code and expect it to pass, so this is a gap in the record and not a known failure. Fix: after M11, run and record settlement-funding-service-tests.cs, metered-capability-gate-tests.cs, both principal store contract test files, add-existing-passkey-tests.cs, entra-ticket-processor-link-tests.cs, entra-ticket-processor-bootstrap-tests.cs and account-merge-tests.cs, then ./bin/dev template-smoke. Recurrence: in each fix pass, record the test files that reach every changed source file.

## Reviewer notes

I reviewed the fix delta from ef19d0b6d to 7a6b43092 against the task, the implementer's restatement and the ten round 1 findings, and followed the changed code to its callers.

All ten earlier findings are fixed. The recursive query returns one survivor per distinct id, keeps ids that have no principal row, and reports a cycle. Caching the bootstrap ids per scope is safe for the merge, because the agent-link step needs the roles from before the merge and the last-administrator check resolves the configured ids again. The feedback retry is correct because the next version is computed from the restored original value. The profile and link updates reload their rows inside the guard, so they do not have the same replay problem. Credential adds still surface a merged owner as InvalidOperationException, which is what the three add paths catch before they return the new problem.

Two new suggestions are open. M11: the lookup returns a set, so it cannot give the survivor for each id as task 693 needs, and a second lookup remains. M12: the recorded test runs do not cover the settlement, ledger and Microsoft 365 link edits in this fix pass, and template smoke was not repeated.

I ran no gates and no targeted command. The restatement matches the task, so there is no misread.
