## Goal (implementer restatement)

After this task the surviving account gets everything both accounts had. The merge happens completely or not at all.
- B gets the union of both accounts' roles. A missing role is never a reason to refuse the merge.
- History is not rewritten. Records of what A did keep naming A.
- What A owned moves to B, and the history says so.
- The merge is all or nothing. A notification that can be missed is not good enough for this.
- Only people's accounts can be merged. A merge that involves an agent account is refused, whichever side it is on. The code allows any mix today.
- A's personal chat key moves to B when B has none. Otherwise it is deleted. This replaces task 399's choice to always delete it.
- After a merge, an agent's grants stay limited to what they gave just before it. The person can widen them later.
- Accounts merged before this task are counted first. Whether to repair them is decided from that count, as separate work.

- Add the operation, the step interface and the merge record. Add the migration with `dev db add-migration`. Do not edit `Initial`.
- Move both callers to it, and correct the text about merging in the Design regions, `overview.md` and `auth.md`.
- Add a step for each "moves" row in the table above.
- Add the table test. Show that it fails for an undeclared table and for a "moves" rule without a step.
- Test on Postgres that a failure in each step, one at a time, leaves both accounts unchanged.
- Test roles through both callers: A is the only administrator, B becomes administrator, A holds no roles, and removing B's role is refused as the last administrator. Cover the Member default and a configured administrator.
- Test credits on Postgres: a credit and a debit at the same time as the merge, a credit that arrives after it, and a repeat after a lost commit reply. No credit is lost or doubled.
- Test RR-identity-07 on both account stores: an add after the merge is refused, and an add that overlaps the merge does not stay on A. First show that it fails without the guard.
- Test two merges at once, A into B and B into A. One succeeds and nothing deadlocks.
- Test a feedback item with a filer reply from A: B can open it and reply, and A's reply still names A.
- Test every combination of open agent links, and that no agent gains a permission.
- Test the lookup through two merges.
- Test through both callers that a merge is refused when either account is an agent, and that nothing changes.
- Test the chat key on Postgres: moved and readable by B, deleted when B has one, and unreadable.
- Write a read-only query that counts accounts merged before this task, and how many of them still have roles, a credit balance, feedback, open links or a profile. Put the query and the counts in the results, with no ids or personal data. Name each database that was counted and any that was not. Repair nothing.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, `dev template-smoke` passes, and `ganda repo audit` passes.

## Session

- Fix pass 3 addressed M11 and M12. The last-administrator simulation now uses the same store lookup as the role resolver. Removed the separate host traversal and documented the audit rule on IPrincipalStore.

- Fix pass 2 addressed M1 through M10. The first targeted run found two fixture assumptions. The database already seeds built-in roles, and the shared HTTP fixture must skip retired accounts when resetting administrator assignments. Both fixtures were corrected.

- Read the task 663 challenges for RR-identity-01 and RR-identity-07. Reproduced the late credential add on the unguarded in-memory store and separately on PostgreSQL with the guard removed. Both accepted the write. Restored the guard before validation.
- Generated the new migration with `./bin/dev db add-migration AccountMerges`. Initial is unchanged.
- The PostgreSQL tests inject an exception after each step and replay a committed merge id to simulate a lost commit reply. They use independent contexts for competing writes. No network fault was injected.
- The development stores serialize merges but do not roll back completed steps after a failure. Task 674 retains responsibility for Microsoft 365 handle conflicts.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-25T12:41:07Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d0d039b3-5666-4e60-8615-646969fcae7b, max-turns 200, artifacts verdict.json — 2026-12-25T12:45:38Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-25T13:00:00Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-25T13:28:02Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-25T14:00:27Z

## Results

Both passkey and Microsoft 365 linking now merge active human accounts through a single operation. PostgreSQL locks the accounts in order and commits ownership transfers, retirement and an immutable proof record together. The survivor keeps both accounts’ roles, active credentials and credits, receives feedback and open links, and fills profile and chat-key gaps. Historical authorship stays intact. Agent grants are limited to their pre-merge permissions. Writes that race retirement are checked under lock, and late credits follow the survivor. PostgreSQL maps each requested account id to its final survivor in one recursive query. Bootstrap administrators are resolved once per scope. Feedback retries keep the caller’s original version, and a late write reports which account to use.

The local TimeWarp Architecture Aspire database `postgres-db` contained one retired account. It retained a profile. Counts for stored roles, positive credit balances, owned feedback (including attachments) and open links were all zero. No data was repaired. No deployed database was identified or counted. The unrelated Aspire application and monitoring databases were excluded.

### How to validate

Smoke — link a second human account using a passkey or Microsoft 365. Expect the surviving user to retain the only administrator role, both sign-in methods and the combined balance. Check that the last administrator cannot be removed. Try an agent on each side and expect refusal without a transfer.

Smoke — run this before the migration against the local application database. Expect one aggregate row without account identifiers.

```sql
BEGIN READ ONLY;
SELECT count(*) AS merged,
 count(*) FILTER (WHERE EXISTS (SELECT FROM identity.principal_roles WHERE "PrincipalId" = p."Id")) AS roles,
 count(*) FILTER (WHERE EXISTS (SELECT FROM payments.credit_balances WHERE "PrincipalId" = p."Id" AND "Balance" > 0)) AS credit,
 count(*) FILTER (WHERE EXISTS (SELECT FROM feedback.feedback_items WHERE "OwnerPrincipalId" = p."Id")
                    OR EXISTS (SELECT FROM feedback.feedback_attachments WHERE "OwnerPrincipalId" = p."Id")) AS feedback,
 count(*) FILTER (WHERE EXISTS (SELECT FROM agent_links.agent_links WHERE "HumanPrincipalId" = p."Id" AND "AgentHumanLinkStatus" IN (1,2))) AS open_links,
 count(*) FILTER (WHERE EXISTS (SELECT FROM profiles.profiles WHERE "Id" = p."Id")) AS profiles
FROM identity.principals p WHERE p."MergedIntoPrincipalId" IS NOT NULL;
ROLLBACK;
```

### Gates

- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test` with the following files in one invocation passed all 29 groups with 0 failures.
  - `tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs` passed.
  - `tests/libraries/timewarp-402-tests/settlement-funding-service-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/add-existing-passkey-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-bootstrap-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-link-tests.cs` passed.
  - `tests/libraries/timewarp-identity-tests/in-memory-principal-store-contract-tests.cs` passed.
  - `tests/container-apps/web/web-infrastructure-tests/ef-principal-store-contract-tests.cs` passed.
- `tests/common/timewarp-testing/principal-store-contract-tests/merge.cs` is a shared base without a standalone runfile guard. Both concrete test files executed its cases.
- `entra-ticket-processor-fixture.cs` and the infrastructure test project's `global-usings.cs` are support files without standalone runfile guards. The selected projects compiled them.
- `./bin/dev template-smoke` passed for the default generated app, including its build, standalone tests and Jaribu projects.
- `ganda repo audit --fix` passed 46 checks with 0 failures. The one informational warning concerned task 694 in another live worktree.

### Review fix pass 2

Smoke by running the three files below together with `./bin/dev test`. Expect one bootstrap lookup across repeated role checks, successful replay after a transient feedback save failure, and HTTP 409 with the surviving-account guidance when an administrator edits a retired account.

- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test` passed all three groups in one invocation.
  - `source/container-apps/web/features/admin/principals/effective-roles-resolver-tests.cs` passed.
  - `tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs` passed, including mapped column rules, registered steps, grant limits, avatar conflicts, concurrency translation and late writes.
  - `tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-list-set-roles-tests.cs` passed.
- `global-usings.cs` and `principals-authorization-fixture.cs` are support files without standalone runfile guards. The projects compiled them.

- `ganda repo audit --fix` passed 46 checks with 0 failures. The informational warning concerned task 694 in another live worktree.

### Review fix pass 3

Smoke by resolving A, B, an unrelated account and A again after A merges into B and B into C. Expect both stores to return three entries. A and B map to C and the unrelated account maps to itself.

- `./bin/dev build` passed with zero warnings and errors after fixing TWA0023 parameter names and IDE0008 in the tests and query.
- `./bin/dev test` passed 32 groups with zero failures in one invocation. The CLI selected project tests for the files without standalone guards.
  - `tests/libraries/timewarp-identity-tests/in-memory-principal-store-contract-tests.cs` passed (project test, no standalone guard).
  - `tests/libraries/timewarp-402-tests/settlement-funding-service-tests.cs` passed (project test, no standalone guard).
  - `tests/libraries/timewarp-402-tests/metered-capability-gate-tests.cs` passed (project test, no standalone guard).
  - `tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs` passed (project test, no standalone guard).
  - `tests/container-apps/web/web-infrastructure-tests/ef-principal-store-contract-tests.cs` passed (project test, no standalone guard).
  - `source/container-apps/web/features/admin/principals/effective-roles-resolver-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-list-set-roles-tests.cs` passed (project test, no standalone guard).
  - `tests/container-apps/web/web-server-integration-tests/features/identity/add-existing-passkey-tests.cs` passed (project test, no standalone guard).
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-bootstrap-tests.cs` passed (project test, no standalone guard).
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-link-tests.cs` passed (project test, no standalone guard).
- `./bin/dev template-smoke` passed for the default generated app.
- `ganda repo audit --fix` passed 46 checks with zero failures and one informational warning for the separate live task 694.

### CI fix pass 4

Run 51792600600 found stale AgentHumanLink goldens. The integration job also failed. `./bin/dev test --project web-server-integration-tests` reproduced 19 failures out of 776 because both isolated Entra hosts lacked AccountMerger. They now share the account registrations and run the role step.

Smoke by running `./bin/dev regenerate-generated` and checking the AgentHumanLink goldens for drift. Expect no further changes. The regeneration updated the domain property and EF configuration.

- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/entra-{challenge-*-tests,oidc-handler-round-trip-tests}.cs` passed all 19 cases in one invocation. These are project tests without standalone guards. The shared fixture runs through the challenge classes.
  - `entra-challenge-bootstrap-tests.cs` passed 7.
  - `entra-challenge-link-tests.cs` passed 7.
  - `entra-challenge-rejection-tests.cs` passed 4.
  - `entra-oidc-handler-round-trip-tests.cs` passed 1.
- `ganda repo audit --fix` passed 46 checks with zero failures and one informational warning for live task 694.

### Review disposition

Clean after four rounds with one general reviewer. All 12 findings are fixed (4 bugs, 6 suggestions, 2 nits). None are open or accepted as exceptions. Round 4 covered CI fix pass 4 and raised nothing new. The rounds are under `review/`, and the last merged list is `review/round-4/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9, M10
- Round 2: Blocked — open M11, M12
- Round 3: Done
- Round 4: Done
