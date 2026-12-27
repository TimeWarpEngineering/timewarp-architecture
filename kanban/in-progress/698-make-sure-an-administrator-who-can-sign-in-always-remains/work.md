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

Role permission removal can cause the same lockout. ProtectedCoreConflict protects Administrator only. Grant Operator both admin.roles.manage and admin.principals.manage, switch the sole administrator to Operator, then use SetRolePermissions to remove admin.principals.manage from Operator. That path accepts the edit. This separate role-definition write is recorded here as requested and remains a follow-up.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T20:49:52Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8ec58d48-c650-4991-8e54-de6437a41721, max-turns 120, artifacts verdict.json — 2026-12-27T20:52:47Z

## Results

Role changes now count only active humans whose effective roles grant `admin.principals.manage`. The shared guard preserves bootstrap administrators, including merged successors, and checks proposed role defaults. In memory the check and replacement share the merge semaphore. PostgreSQL serializes role writers with a transaction-scoped table lock while allowing reads. The first administrator claim is unchanged.

### How to validate

- Smoke with two active administrators and submit simultaneous demotions against different targets. Expect one success, one 409 and exactly one stored Administrator on either store.
- Smoke with a sole active human and an agent or quarantined human holding Administrator. Expect 409 and unchanged roles for the active human.
- `./bin/dev build` passed with 0 warnings and 0 errors after fixing IDE0011.
- `./bin/dev test` ran the following project test files in one invocation. Neither is a standalone JARIBU_MULTI runfile.
  - `tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs` passed, including the four previously failing cases.
  - `tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-list-set-roles-tests.cs` passed, including the merged-account and one- and two-administrator HTTP checks.
- `ganda repo audit --fix` passed with 49 checks, 0 failures and 2 notices (another live task and 42 unmatched written paths).

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
