## Goal (implementer restatement)

- Make sure an administrator who can sign in always remains
- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- Only an active human counts, with a role that grants `admin.principals.manage`. Keep counting configured bootstrap administrators and other roles that grant the permission.
- The count and the write happen together, in the database store and in the in-memory store. Two simultaneous demotions cannot both succeed.
- Put the rule in one shared place (`AdminLockoutGuards` is the current home). 704 needs the same rule for locking an account.
- Do not change `TryClaimFirstAdministratorAsync`. Ignoring a retired administrator there would make the next person to register the administrator.

- Reproduce each finding and record the result.
- Test: an agent with the Administrator role beside one human. Demoting the human is refused.
- Test: an inactive human administrator beside one active one. Demoting the active one is refused.
- Test on both stores: two administrators demote each other at the same time. Exactly one succeeds.
- Check whether removing the permission from a role can cause the same lockout, and record the answer.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Session

2026-12-28 — Read RR-authz-01 and checked the post-678 implementation.

Before production changes, `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs` failed all four new cases. The agent and quarantined human each allowed a 200 instead of 409. Both the memory and independent Postgres contexts returned [200, 200] after both requests read the assignments.

Role permission removal can cause the same lockout. ProtectedCoreConflict protects Administrator only. Grant Operator both admin.roles.manage and admin.principals.manage, switch the sole administrator to Operator, then use SetRolePermissions to remove admin.principals.manage from Operator. That path accepts the edit. This separate role-definition write is recorded here as requested and is tracked in [698-001](../../to-do/698-001-prevent-role-permission-edits-from-removing-the-last-active-human-administrator/task.md).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T20:49:52Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8ec58d48-c650-4991-8e54-de6437a41721, max-turns 120, artifacts verdict.json — 2026-12-27T20:52:47Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T21:08:25Z

### Round 1 fixes

- M1. Made TrySetRoleIdsAsync mandatory. Each of the four read-only doubles explicitly declines conditional writes.
- M2. Reserved 698-001 with `ganda kanban reserve --parent 698 --title` so its spec lands with this branch without leaving the claim. It requires serialization with assignment writes and a handler regression test.
- M3. Added handler cases for an unassigned bootstrap human, a sole bootstrap administrator clearing stored roles, and an Operator with the management permission. Each asserts 200 and an empty stored assignment for the target.
- M4. Expanded the test selection to include the six suites identified in review.
- M5. Updated the Principals page to explain why agents and inactive accounts cannot replace the last active human.

## Results

Role changes now count only active humans whose effective roles grant `admin.principals.manage`. The shared guard preserves bootstrap administrators, including merged successors, and checks proposed role defaults. In memory the check and replacement share the merge semaphore. PostgreSQL serializes role writers with a transaction-scoped table lock while allowing reads. The first administrator claim is unchanged. The Principals page explains who counts, and every store must implement conditional writes.

[Principals page screenshot](evidence/principals-page.png)

### Review disposition

- Outcome: clean. Two rounds, effort 2, roster `general`.
- Final counts: 0 open, 5 fixed (4 suggestions M1 to M4, 1 nit M5), 0 wontfix. Round 2 raised no new findings.
- The remaining lockout through role permission edits is tracked in 698-001.
- Records: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

### How to validate

- Smoke by clearing stored roles while either the target or another active human is a configured bootstrap administrator, or another active human holds Operator with `admin.principals.manage`. Expect 200 and no stored roles for the target.

- Smoke with two active administrators and submit simultaneous demotions against different targets. Expect one success, one 409 and exactly one stored Administrator on either store.
- Smoke with a sole active human and an agent or quarantined human holding Administrator. Expect 409 and unchanged roles for the active human.
- Initial pass ran `./bin/dev build` (0 warnings and errors after IDE0011), `./bin/dev test` on two project files and `ganda repo audit --fix` (49 checks, 0 failures, 2 notices).
  - `tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs` passed the four previously failing cases.
  - `tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-list-set-roles-tests.cs` passed the merged-account and one- and two-administrator HTTP checks.
- Fix pass `./bin/dev build` passed with 0 errors and 0 warnings.
- Fix pass `./bin/dev test` with the following nine paths in one invocation passed. The first six are project tests without a standalone JARIBU_MULTI guard. The final three are runfiles.
  - `tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs` passed (13 tests).
  - `tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs` passed (11 tests).
  - `tests/container-apps/web/web-server-integration-tests/features/identity/add-existing-passkey-tests.cs` passed (7 tests).
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-link-tests.cs` passed (7 tests).
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-bootstrap-tests.cs` passed (9 tests).
  - `tests/container-apps/web/web-server-integration-tests/features/admin/principals/role-resolution-failure-tests.cs` passed (2 tests).
  - `source/container-apps/web/platform/authorization/delegated-rights-guard-tests.cs` passed (9 tests).
  - `source/container-apps/web/features/admin/roles/set-role-permissions/set-role-permissions-tests.cs` passed (15 tests).
  - `source/container-apps/web/features/admin/principals/effective-roles-resolver-tests.cs` passed (18 tests).
- Browser smoke with `aspire run --isolated` because the default dev ports were occupied. The first Debug launch missed the Wasm DevTools dependency during Release test restores. Retrying separately succeeded. Signed in with the first virtual passkey through Playwright CLI and verified the active human rule and exclusions above the populated list at `/Admin/Principals`.
- Fix pass `ganda repo audit --fix` passed 50 checks with 0 failures and one written-paths warning for 42 unmatched paths.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Done
