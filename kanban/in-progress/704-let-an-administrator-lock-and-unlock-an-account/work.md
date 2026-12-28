## Session

- Implementation: 01a2ba99-f9d8-72c0-8399-b0d917a54b84 (2026-12-28)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T03:58:22Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T04:09:08Z
- Conflict: verify found origin/master (169b7b3cb) conflicting in source/container-apps/web/platform/postgres/migrations/PostgresDbContextModelSnapshot.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-28T03:58:27Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 40e5de97-a5b0-48e7-9fdf-44c00c592a15, max-turns 200, artifacts verdict.json — 2026-12-28T04:13:29Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T04:35:26Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T04:46:04Z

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

Administrators can confirm a lock or unlock on the principal detail page or set the desired state through the API. Directory jobs use the same last-administrator protection and history. Each change records the acting principal and any delegated subject, or the sync name. Lock history appears in a separate card with account links and UTC times whenever entries exist. Only viewers with management permission see the access controls on unmerged accounts. The PostgreSQL migration stores each change alongside the account update in one transaction. Open Interactive Server pages redirect locked users to sign-in on their next action.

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

#### Round 1 fixes

M1 and M2 add circuit, HTTP and delegated actor tests. M3 replaces the unreleased migration with `20261228042037_AddAccountLocks` and stores typed actor fields. M4 separates the history from confirmation and shows linked accounts and UTC instants. M5 documents the lock terminology and uses it in refusals. M6 marks the desired-state command idempotent.

- Default Aspire ports were occupied on `./bin/dev run`. Smoke with `Postgres__UseDataVolume=false aspire run --isolated --apphost source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj`, create an administrator and member with virtual passkeys, then lock, unlock and lock the member again. Open the unlock confirmation.
- Expect Locked to say yes and three unnumbered entries under Lock history, newest first. Verified the first link opened the acting principal and Rename in the member’s open Settings tab redirected to Login. See [the locked member](evidence/principal-detail-page.png).
- `./bin/dev build` passed with 0 warnings and 0 errors after fixing analyzer findings and relocating the generated snapshot.
- `./bin/dev test` selected the seven paths below together. The first two are standalone runfiles. The other five have no standalone guard and ran through their projects.
  - `source/container-apps/web/features/admin/principals/get-principal/get-principal-tests.cs` passed for actor, time and sync history.
  - `source/container-apps/web/platform/authorization/delegated-rights-guard-tests.cs` passed on targeted rerun with `./bin/dev test` after correcting variable declarations and disposing the test boundary. Both self-targets are refused and another account records both IDs.
  - `tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-list-set-roles-tests.cs` passed for HTTP 401, 403, 400, 409 and 200 with the administrator in history.
  - `tests/container-apps/web/web-server-integration-tests/features/identity/account-lock-circuit-handler-tests.cs` passed for host registration, anonymous access, dispatch before lock and after unlock, and forced Login navigation while locked.
  - `tests/container-apps/web/web-infrastructure-tests/ef-pending-migrations-probe-tests.cs` passed both classes with the new migration.
  - `tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs` passed for concurrent locks and persisted sync history.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs` passed for principal detail editing and navigation.
- `ganda repo audit --fix` passed 50 checks with 0 failures. The existing written-paths warning lists 43 unmatched paths.

#### Round 2 fixes

M7 moves Lock history into its own Section. M8 applies the manage policy to the entire Account access Section and omits it for merged accounts.

- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test` ran both files together through their project. Neither has a standalone runfile guard.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/base/save-outcome-tests.cs` passed.
- Smoke with the isolated Aspire command above. As administrator open a fresh member, lock, unlock, lock again and open the unlock confirmation.
- Expect no history card initially, then three entries in a separate card with the same heading style as Account access. Verified both states with Playwright and refreshed [the principal detail screenshot](evidence/principal-detail-page.png). For a merged account or a read-only viewer expect no Account access card. Those conditions were checked in the markup only.
- `ganda repo audit --fix` passed 50 checks with 0 failures. The existing written-paths warning lists 43 unmatched paths.

#### Review disposition

Clean after 3 rounds with one general reviewer at effort 2. All 8 findings are fixed (3 suggestions, 5 nits) and none is open or wontfix. The framework is in [review-framework.md](review/review-framework.md) and each round is under `review/round-N/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Round 2: Blocked — open M7, M8
- Round 3: Done
