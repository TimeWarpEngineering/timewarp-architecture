## Session

- Implementation: 01a2ba99-f9d8-72c0-8399-b0d917a54b84 (2026-12-28)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T03:58:22Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T04:09:08Z
- Conflict: verify found origin/master (169b7b3cb) conflicting in source/container-apps/web/platform/postgres/migrations/PostgresDbContextModelSnapshot.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-28T03:58:27Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 40e5de97-a5b0-48e7-9fdf-44c00c592a15, max-turns 200, artifacts verdict.json — 2026-12-28T04:13:29Z

## Goal (implementer restatement)

Let an administrator lock and unlock an account
- An administrator with `admin.principals.manage` can lock and unlock an account from its admin page. The API works for the same permission.
- After a lock, existing sessions and agent tokens stop working on their next request. Agents linked to a locked person can no longer act for them. Check a page that is already open with interactive server rendering, because its connection may outlive the cookie.
- The last administrator cannot be locked, and two administrators cannot lock each other at the same time. Use the shared rule from 698.
- Unlocking restores what the account had. Locking does not remove roles, credentials, links or data.
- Record who locked or unlocked the account and when, and show it on the admin page. Keep the history of earlier locks. An optional reason is allowed.
- The operation can be called by server code as well as by the page, so that an app's own directory sync can lock an account through the same rules and record. The record then names the sync instead of a person.
- A merged account cannot be locked or unlocked. The surviving account can.
- Use one word for this in the interface, the API and the documentation, and record the choice.
- Add the operations, the record with its migration, and the controls on the admin page with a confirmation.
- Test each way in after a lock: session cookie, passkey, Microsoft 365, agent token, and an agent acting for the person. Test them again after the unlock.
- Test that the last administrator is refused, and that two simultaneous locks leave one administrator.
- Test that a caller without the permission is refused, and that the record names the right actor and time.
- Run `dev template-smoke`.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.
- CrunchIt 008-002 and 008-004 wait for this. Their directory sync locks people whose Microsoft account is disabled, and unlocks them when it is enabled again. Which accounts are locked is CrunchIt's decision and does not belong here.
- An administrator can be locked while another one remains. Decide whether they may lock themselves, and record the reason.

## Decisions

- Use **lock** and **unlock** for the UI, API and documentation. The admin detail and list responses now return `isLocked` in place of `isQuarantined`. The identity library keeps its existing internal terminology.
- Permit self-lock when another active human administrator remains. This allows a voluntary suspension without compromising recovery. The delegated rights guard still prevents an agent acting for a person from targeting either party.
- Trusted jobs use scoped `AccountLockService.SetFromSyncAsync`. The public command has no actor field. A repeated state is a no-op. This version records actor and UTC time without an optional free-text reason.
- Locking suspends access. Existing credentials, grants and links are retained. A still-valid token can work again after unlock. A browser that cleared its rejected session must sign in again.
- The circuit guard reads the original identity in a fresh store scope on each inbound activity. The first browser pass exposed a dispatcher failure when the check discarded the synchronization context. Keeping that context fixed normal rendering and allows forced sign-in navigation on refusal.

## Results

Administrators can confirm a lock or unlock on the principal detail page or set the desired state through the API. Directory jobs use the same last-administrator protection and history. The PostgreSQL migration stores each change alongside the account update in one transaction. Open Interactive Server pages redirect locked users to sign-in on their next action.

### How to validate

- Smoke with `./bin/dev run` and two Playwright browser sessions. Sign up the first administrator and a member with virtual passkeys. Leave the member on Settings and lock them from Admin → Principals. Click Rename in the open Settings tab, unlock from Admin and sign in again.
- Expect the open Interactive Server page to go to Login without opening the editor. The same passkey works after unlock and the Member role remains. Both changes appear newest first with actor and UTC time. Verified on PostgreSQL, including HTTP 403 from a member and 409 for the sole administrator. See [the confirmation and history](evidence/principal-detail-page.png) and [browser details](evidence/readme.md).
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test` ran all nine files below in one invocation. The two co-located files are runfiles. The other seven have no standalone guard and ran through their owning projects.
  - `source/container-apps/web/features/admin/principals/get-principal/get-principal-tests.cs` passed.
  - `source/container-apps/web/features/admin/principals/list-principals/list-principals-tests.cs` passed.
  - `tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/agent-links/agent-link-delegation-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-protected-endpoint-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-token-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-last-used-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/passkey-authentication-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs` passed.
- `./bin/dev check-version` passed for 2.0.0-beta.49 against 2.0.0-beta.48.
- `./bin/dev template-smoke` passed including 700 web, 14 API and 19 shared tests.
- `./bin/dev template-smoke --variant SmokeNoPostgres` passed including 603 web, 14 API and 19 shared tests.
- `ganda repo audit --fix` passed 50 checks with 0 failures after shortening the authentication guide to the line cap. The written-paths warning lists 43 unmatched paths outside this change.

#### Verify fix for the PostgreSQL snapshot

Merged `origin/master` at `169b7b3cb` into the task branch. The snapshot and the target model for `20261228031433_AddAccountLocks` both include the earlier `20261228021027_FooterLinks` column and its JSON default. The migration operations are unchanged.

- Smoke with `./bin/dev build` and a single `./bin/dev test` invocation with both files below. The build passed with 0 errors and 0 warnings. Both files ran through their owning project because they have no standalone guard.
- `tests/container-apps/web/web-infrastructure-tests/ef-pending-migrations-probe-tests.cs` passed both classes. Expect no model drift, a replayable deployment script and only AddAccountLocks pending after FooterLinks.
- `tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs` passed. Expect concurrent lock attempts to leave an active administrator.
- `ganda repo audit --fix` passed 50 checks with 0 failures. The existing written-paths warning still lists 43 unmatched paths.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
