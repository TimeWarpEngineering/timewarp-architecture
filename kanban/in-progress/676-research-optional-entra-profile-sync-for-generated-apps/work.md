# Work notes

The spec is `task.md`. It changed on 2026-12-28 while the first pass was being
written: the sync is by hand only.

## Session

- First pass, stopped before it was finished: a sync with a schedule, a brake, an
  on/off switch and states. Screenshots show it ran. Full gate results are unknown.
- Resumed task 676 for manual runs on 2026-12-28.
- Fix pass for review round 1, findings M1 through M9.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T13:34:21Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 5abc4a4f-dede-438e-aba9-cd9dff238cb1, max-turns 200, artifacts verdict.json — 2026-12-28T13:38:38Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T13:59:28Z

- Fix pass 3 addresses round 2 finding M10, keeping first-match previews consistent with Apply.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T14:11:51Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T14:25:54Z
- Conflict: ci found origin/master (e3ab13a1a) conflicting in tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-28T14:17:50Z
- Implement oracle: implement-fix-5 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T14:34:28Z
- Implement oracle: implement-fix-6 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T15:17:29Z

## Goal (implementer restatement)

Create and update accounts from the Microsoft 365 directory

- Directory reader with paging, retry and the fields above
- Rule for who is included, with a seam for a product
- Preview with ticks that are remembered, and apply
- Create, match, update, lock and unlock
- History: who applied it, when, and what changed
- Remove any schedule, background service, brake, on/off switch and sync state machine from the work already on this branch
- Admin page and menu entry, in light and dark, and on a narrow screen
- Setup guide, `dev entra setup`, and the documentation for a product that uses it
- Tests with a fake Graph: several pages, a failure on the second page, 429, no consent, an expired secret, an existing account, a merged account, a person who changed their name, an administrator's lock, the last administrator, an unticked person, a change between preview and apply, two administrators at once
- Record screenshots of the preview, an applied run and each problem, with made-up people

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9
- Round 2: Blocked — open M10
- Round 3: Done
- Round 4: Blocked — open M11
- Round 5: Blocked — open M12
- Round 6: Done
## Notes

- Regenerated the unreleased migration with `./bin/dev db add-migration AddDirectorySync` after restoring the prior snapshot. Only tenant and snapshot are stored in the new table. Removed the old screenshots and replaced the first-pass runtime claim with what the evidence establishes.
- Preview keys expire after 20 minutes and are local to the web process. A restart or a request reaching another replica requires a fresh read. Apply reads Graph before entering the database transaction and compares against current accounts inside it. PostgreSQL serializes directory writes with an advisory lock. The in-memory variant serializes writes within its process.
- The shared Aspire dashboard port was occupied. For browser evidence, ran the development web server directly on localhost:51676 with in-memory stores, synthetic Entra settings, and a temporary fake HTTP handler. Removed the handler before the Release build. Used playwright-cli with a virtual passkey. No tenant data or real consent was used.

### Review round 1 fixes

- M1–M3. An unlinked credential alone never proposes a lock. Apply records exclusions even when the lock is skipped, unticked or refused. Profile reads resolve merged account IDs in one batch.
- M4. A successful Authentication save refreshes sign-in methods and the menu in the open session.
- M5–M6. Separate tests cover the migrated PostgreSQL database, concurrent administrators, HTTP authorization, antiforgery, encoding and failure responses. Only a busy run reports conflict. Diagnostics log the exception type and available HTTP status or SQLSTATE without the exception message.
- M7–M9. The preview identifies first matches and shows previous and new values. Application handlers can consume the directory interfaces. A present but null user type is unclassified. Missing fields still fail the read.

### Review round 2 fix

- M10. The first-match preview and Apply share the name and email replacement rules. The preview shows an arrow for a profile field only when its value changes. The regression test starts with a credential and a personal profile, applies the preview, and checks the directory record and both saved personal fields.

## Results

Administrators can read their home Microsoft 365 directory, review individual changes and apply selected accounts. On a first match, the preview identifies personal names and email addresses that Apply will keep. Apply leaves changed selections untouched, remembers exceptions for new accounts and locks, and records who applied each run. Application handlers can read directory membership through IDirectoryProfiles immediately after a merge. Unlinking Microsoft 365 alone keeps the account active. The setup guide explains consent and how to replace the eligibility rule. Nothing runs automatically.

### How to validate

- Smoke with a consenting test organization by following the [setup guide](../../../skills/tw-deploy/references/entra-provisioning.md#optional-home-directory-sync), applying the migration and enabling Microsoft 365 sign-in. Keep first-time bootstrap off. As a settings administrator, open Directory sync, read people, untick one new person and apply. Sign in as a selected person. Read again, then disable a synced test user in the directory and repeat after replication. Restore that user and repeat.
- Expect no account changes until Apply, successful sign-in for the new known account, a remembered unticked row, and matching lock and unlock proposals. An administrator lock stays in place. Compare counts and account IDs with history. Steven performs this live check after consent.
- Browser smoke passed with synthetic people. Eight accounts were created, the guest and kiosk were skipped, a changed selection was left alone, and seven accounts were locked and then unlocked. The 390-pixel preview had no horizontal overflow.
- Navigation evidence in [light mode](evidence/nav-menu.png), [dark mode](evidence/menu-dark.png) and the [phone drawer](evidence/menu-narrow.png).
- Review the [preview](evidence/admin-directory-sync.png), [narrow dark preview](evidence/preview-narrow.png), [applied run](evidence/applied.png), [remembered choice](evidence/changed.png), [stale selection](evidence/stale.png), [locks](evidence/locks.png) and [unlocks](evidence/unlocks.png).
- Check the recovery messages for [missing consent](evidence/denied.png), [refused credential](evidence/secret.png) and [service failure](evidence/down.png).
#### Initial implementation

- `./bin/dev build` passed with 0 errors and 0 warnings after correcting compiler and analyzer diagnostics.
- `./bin/dev test source/container-apps/web/features/admin/principals/get-principal/get-principal-tests.cs source/container-apps/web/features/identity/get-sign-in-methods/get-sign-in-methods-tests.cs tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs --no-build` passed all three files in one call.
  - `get-principal-tests.cs` passed the account lock and history checks.
  - `get-sign-in-methods-tests.cs` passed the availability and serialization checks.
  - `directory-sync-tests.cs` passed as a filtered web-server-integration-tests class. It has no standalone JARIBU_MULTI guard.
- `./bin/dev check-version` passed for 2.0.0-beta.49.
- `./bin/dev lint-skills` passed all 17 skills and both evaluation files using the pinned vally 0.19.0 from a temporary npm install after the default shim failed to report a version.
- `./bin/dev template-smoke --variant SmokeNoPostgres` passed after fixing RCS1163 and IDE2003 in the generated in-memory store. The generated build, 15 standalone tests and Jaribu suites (604 web, 14 API, 19 shared) passed. The store fix also passed the Release build and a focused rerun of `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs --no-build`.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 5 warnings.

#### Review round 1 fixes

- `./bin/dev build` passed with zero warnings and errors after fixing logging and test diagnostics.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs --no-build` passed both filtered integration classes. Neither file is a standalone runfile.
  - `directory-sync-tests.cs` passed 11 tests, including the migrated PostgreSQL host and HTTP endpoint, with none skipped.
  - `authentication-page-draft-tests.cs` passed 12 tests, including the refreshed menu after save, with none skipped.
- `./bin/dev lint-skills` passed with the pinned vally CLI.
- `./bin/dev check-version` passed for 2.0.0-beta.49.
- Playwright CLI smoke on the development server with a virtual passkey and a temporary synthetic Graph handler supplied through an external Debug build target. Save Microsoft 365 off, then on, in [Authentication](evidence/admin-authentication.png). Expect the Directory sync entry to disappear and return without a reload. Both transitions passed. After applying seven people and leaving one unticked, [the next preview](evidence/changed.png) showed Ada River → Ada Vale and retained the unticked choice.
- `ganda repo audit --fix` passed 49 checks with zero failures and five warnings.

#### Review round 2 fix

- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs --no-build` passed all 12 tests with none skipped. This file runs as a filtered integration class and has no standalone runfile guard.
- Smoke with Playwright CLI on the local development web server using a virtual passkey and an external Debug target with synthetic Graph data and an existing personal profile. Read people, inspect the [first match](evidence/first-match.png), then apply. Expect both personal fields marked as kept and one update with zero accounts created. Both checks passed.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings.

#### CI conflict resolution

Merged origin/master at e3ab13a1a into the task branch. The extracted authentication draft host now renders the menu for an administrator with SettingsWrite and scripts the sign-in response alongside the tenant lookup errors. Removed the duplicate scripted server.

- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs --no-build` passed all 18 tests with none skipped. This integration class exercises `authentication-draft-host.cs` and has no standalone runfile guard.
- Smoke by saving authentication settings with Entra enabled in the draft test. Expect the sign-in state to expose directory sync and the menu to show `/admin/directory-sync` after save.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings.

##### M11 browser check after the merge

- `./bin/dev build` passed with 0 warnings and 0 errors. This evidence-only pass changed no product or test files.
- Smoke with Playwright CLI on the local Release build in Development using synthetic Entra settings and a virtual administrator passkey. In [Authentication](evidence/admin-authentication.png), save **Offer Microsoft 365 sign-in** off, then on.
- Expect Directory sync to disappear and return without a reload. It was visible, hidden, then visible again with the same browser `performance.timeOrigin` throughout. The replacement screenshot shows the Authentication heading, Organizations lookup, Passkeys and the restored menu entry together.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings.

#### Review round 5 fix (M12)

Move blank lines across the PostgreSQL directives so generation keeps a separator after the local Run function and removes the extra separator when it omits the PostgreSQL integration test. No executable statements changed.

- Smoke both variants below. Expect each generated solution and its dev CLI build to pass without IDE2003 in the store or IDE2000 in the integration tests.
- `./bin/dev build` passed with zero warnings and errors before and after the test spacing fix.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs --no-build` passed 12/12 on both runs. The CLI filtered the integration class because the file has no standalone JARIBU_MULTI guard.
- `./bin/dev template-smoke` passed SmokeDefault, including 15 standalone tests and the web (701), API (14) and shared (19) suites. Compared the test source with directives removed and confirmed the subsequent spacing fix leaves the default output identical.
- `./bin/dev template-smoke --variant SmokeNoPostgres` exposed IDE2000 at generated directory-sync-tests.cs line 314. After moving the separator inside the conditional, the rerun passed 15 standalone tests and the web (604), API (14) and shared (19) suites.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings.

### Review disposition

- Clean after six rounds with one general reviewer. Seven bugs and five suggestions (M1 through M12) are fixed. None are open or wontfix.
- Round 6 reviewed the M12 spacing fix. With the `#if postgres` lines removed, both files keep one blank line between statements, with and without PostgreSQL. The recorded template smoke covers both variants. CI has not run on the fix commit yet, so the `template-smoke` job on PR 922 still has to confirm it.
- Files are `review/review-framework.md` and `review/round-1/` through `review/round-6/`.
