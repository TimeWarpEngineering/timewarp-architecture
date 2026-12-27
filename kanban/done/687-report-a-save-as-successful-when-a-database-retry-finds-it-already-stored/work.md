## Goal (implementer restatement)

Report a save as successful when a database retry finds it already stored
- One shared helper decides whether the row or version found after a retry was written by this same call. If so, the save is a success.
- Use it in the feedback, attachment, profile, account, credential, role, link and settings stores.
- A row or version written by someone else is still reported as a duplicate or a conflict. Never treat a real conflict as success.
- After a retried first registration, the account becomes administrator as usual.
- Correct the sentence in the retry policy's Design region.
- First write a test that throws one transient error after the commit, and confirm the problem. The review read the code and did not drop a connection.
- Run that test for an insert and an update in every Postgres store listed above.
- Test that a real duplicate and a real conflict are still refused.
- Test that first registration with a lost reply still creates the administrator.
- Test that an uploaded attachment keeps its file.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.
- A later change may refuse saves based on an old copy (RR-authz-03, RR-slices-03). It depends on this one, because a retry must recognise its own save first. Do not add it here.
- `EfPrincipalRoleStore` and `EfCreditLedger` already handle a retry. Check them, and change them only if the helper makes them simpler.

## Session

Read RR-slices-02 and RR-x-02. Task 686 is done.

Before the fix, the first feedback test threw one transient Npgsql exception from TransactionCommittedAsync and failed with “Feedback item … already exists.” The real PostgreSQL insert had committed. The interceptor simulates the lost response without disconnecting a socket.

The payment store identifies its own spend by operation id. For these stores the entire transaction is the operation. PostgresSave reads pg_current_xact_id() before commit and checks pg_xact_status on retry. This adds one query on the successful path and an explicit transaction for standalone saves. There is no schema change. The principal guard owns verification for feedback, profile, link and credential writes. Caller-owned transactions keep responsibility for their own commit. EfCreditLedger already uses receipt and debit keys, and EfPrincipalRoleStore already preserves the durable administrator grant, so neither needs a separate change.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T19:07:50Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a9959eec-14fb-43cc-9332-e7a417cae4be, max-turns 120, artifacts verdict.json — 2026-12-27T19:10:35Z

Fix pass for M1 and M2 covers expired attachment removal, scope replacement, avatar deletion and site secret writes.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T19:17:31Z

## Results

A save now reports success when PostgreSQL confirms that this call committed before the reply was lost. The stores keep the original result, including a successful attachment link, and still reject another writer’s duplicate or conflicting version. Regression tests cover inserts and updates in all eight stores, the first passkey registration’s store calls through the administrator grant, and an upload through the handler that keeps its file. Expiry cleanup now returns the storage key for blob deletion even after a lost commit reply. Scope changes, avatar deletes and site secret writes also verify their commits.

### How to validate

- Smoke by running the files below together with `./bin/dev test` from the repository root. They are project tests under `tests/container-apps/web/web-infrastructure-tests/` without standalone JARIBU_MULTI guards. The dev CLI selects their classes.
- Expect each injected lost reply to leave one commit, each update to advance once, and a rolled-back update racing an identical commit to report a conflict. Check that the first account has Administrator and the upload still has its bytes. Expect expiry to return the deleted attachment’s storage key, scope replacement to leave only the new grant, and avatar deletion to leave no row. The site secret should report Inserted, then Replaced, then a successful clear.
- `./bin/dev build` passed with 0 warnings and 0 errors on both the initial and fix passes.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/postgres-save-retry-tests.cs` passed (6 tests initially, all 9 in the fix pass).
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/feedback-postgres-persistence-tests.cs` passed (8 tests in the combined run).
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/profile-postgres-persistence-tests.cs` passed (6 tests in the combined run).
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-principal-store-contract-tests.cs` passed (42 tests in the combined run).
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-role-store-tests.cs` passed (4 tests in the combined run).
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-web-store-contract-tests.cs` passed (15 tests in the combined run).
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-site-settings-store-tests.cs` passed (4 tests in the combined run).
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs` passed (6 tests in the combined run).
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-payment-state-tests.cs` passed (11 tests in the combined run).
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs` passed (11 tests in the combined run).
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/postgres-connection-recovery-tests.cs` passed (4 tests in the combined run).
- `ganda repo audit --fix` passed 50 checks with 0 failures on both passes. One `written-paths` warning reported 42 unmatched paths.

### Review disposition

- Outcome: accepted-exceptions, after 2 rounds at effort 2 with the `general` reviewer. No finding is open.
- M1 (bug): fixed. M2 (suggestion): fixed. M3 (nit): wontfix.
- M3 rationale: a wrong answer needs a Postgres crash before the commit is flushed, and another transaction reusing the same id and committing within the few seconds of retries. Per-row operation ids would need a schema change in every store. This was not reproduced. Decided by the reviewer.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
