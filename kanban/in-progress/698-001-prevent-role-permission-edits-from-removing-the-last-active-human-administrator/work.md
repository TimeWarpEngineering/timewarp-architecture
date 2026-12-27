## Goal (implementer restatement)

Prevent role permission edits from removing the last active human administrator
Task 698 found that SetRolePermissions can leave nobody able to manage accounts. Grant Operator both admin.roles.manage and admin.principals.manage, move the sole administrator to Operator, then remove admin.principals.manage from Operator. ProtectedCoreConflict protects only Administrator.
- Reproduce this sequence in a handler test and expect 409 with the previous grants intact.
- Use AdminLockoutGuards to check the proposed grants against active humans and effective roles, including bootstrap administrators.
- Serialize the check and role-permission write with role assignments and competing permission edits in memory and PostgreSQL.
- Test concurrent assignment and grant removal on both stores and verify a safe edit still succeeds.

## Session

- Implementation by Codex under ganda task work on 2026-12-28.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T22:11:32Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session fc9c974f-990c-4b8c-900a-ffd2b46de02c, max-turns 120, artifacts verdict.json — 2026-12-27T22:14:15Z

- Fix pass 2 addressed M1 and M2 in the role page and server Design regions. M3 extends the validation record below.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T22:24:15Z

## Results

Role permission edits now return 409 and preserve the existing grants when removing account management would leave no active human administrator. The check uses effective roles, including bootstrap access, and covers multiple people relying on the same grant. In memory and PostgreSQL, role edits share the assignment lock from the initial read through the save. Details and scope edits use that lock too because they save a full role snapshot. The role page explains both conflicts. See the [Administrator screenshot](evidence/role-detail-page.png).

### How to validate

- Smoke — Grant Operator both management permissions, move the only administrator to Operator, and try removing admin.principals.manage. Repeat with another active human who has bootstrap access.
- Expect — The first removal returns 409 with both grants intact. With bootstrap access the edit succeeds. When removal wins a race with reassignment, the assignment returns 409 and the human keeps Administrator.
- `./bin/dev build` passed with 0 warnings and 0 errors after correcting analyzer diagnostics.
- `./bin/dev test source/container-apps/web/platform/authorization/delegated-rights-guard-tests.cs tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs` passed both files in one invocation.
  - `source/container-apps/web/platform/authorization/delegated-rights-guard-tests.cs` passed all 9 tests.
  - `tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs` passed all 16 tests, including both store races. This project file has no standalone JARIBU_MULTI guard and ran through the CLI class filter.
- `ganda repo audit --fix` passed with 49 checks passed, 0 failed and 2 warnings. The report mentioned other live task kitchens and 43 unmatched written paths.

#### Round 1 fixes

- `./bin/dev build` passed with 0 warnings and 0 errors.
- Smoke — Open the Administrator role as the first human using a virtual passkey. With Aspire ports occupied, I ran the built Web.Server on https://localhost:51698 in Development and captured the page with playwright-cli.
- Expect — The subtitle explains both protected core permissions and the last active human rule. Verified in the screenshot.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/admin/roles/{roles-endpoint-tests,set-role-permissions-lockout-tests}.cs tests/container-apps/web/web-infrastructure-tests/{account-merge-tests,ef-role-store-tests,in-memory-web-store-contract-tests}.cs` ran the five project files together by class filter. None has a standalone `#if !JARIBU_MULTI` guard.
  - `roles-endpoint-tests.cs` passed 6 tests, including the update and delete round trip.
  - `set-role-permissions-lockout-tests.cs` passed 3 tests through the server host.
  - `account-merge-tests.cs` passed 11 tests.
  - `ef-role-store-tests.cs` passed 4 tests.
  - `in-memory-web-store-contract-tests.cs` passed 15 tests.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 2 warnings. The report noted other active kitchens and 43 unmatched paths.

### Review disposition

- Disposition: clean after 2 rounds, effort 1, `general` reviewer.
- Final counts: 3 suggestions fixed (M1, M2, M3), 0 open, 0 wontfix. No bugs or nits were raised.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
