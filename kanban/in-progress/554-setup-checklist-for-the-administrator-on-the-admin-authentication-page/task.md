# Setup checklist for the administrator on the admin authentication page

## Goal (implementer restatement)

On `/Admin/Authentication`, the first administrator sees which sign-in choices are still open. The checklist is a card above the existing settings form, not a separate page and not a wizard. The server builds the rows from the live site settings and from whether Microsoft 365 is listed as a sign-in method. The five rows are: anyone can create an account with a passkey; Microsoft 365 is wired up but nobody can use it; Microsoft 365 is offered but every sign-in is refused until an organization is accepted; anyone in an accepted Microsoft 365 organization can create an account; a Microsoft 365 account from any organization can sign in. Each row is one sentence about who can get in, with no setting names, and a link to the control that changes that state. A row leaves when its condition is no longer true, or when the administrator marks that state intended. The mark is a stable item id on the site-settings row. It hides the row only while that same condition remains; when the condition goes away the mark is dropped, so the row returns if the state comes back. When no rows remain, the card is not rendered. The list is part of the existing site-settings read (`settings.read`). Marking is its own command (`settings.write`) and a TimeWarp.State action. A later row is one catalog entry (id, condition, sentence, anchor) and does not require a page change. `auth.md` mentions the checklist under "Configured vs enabled". The intended-mark column is a TimeWarp.Identity change, so the migration, the package version, and the platform pins land together.

Acceptance: a row is present only while its condition holds, and absent otherwise; marking it intended removes it; clearing that condition and restoring it shows the row again; a caller without `settings.read` gets no checklist and a caller without `settings.write` cannot mark; the page shows the card when rows exist and omits it when none do.

## Description

The first account on a fresh deployment becomes administrator and then has to work out for
themselves which sign-in settings still need a decision. Nothing tells them that registration is
open to anyone, or that Microsoft 365 is wired but nobody can use it.

Add a setup checklist at the top of `/Admin/Authentication`. Each item names one sign-in setting
that is still in a state worth a decision, says what that state means in plain words, and points
at the control that changes it. It is a checklist, not a wizard: it stays on the page and an item
leaves only when its condition is gone or the administrator says the current state is intended.

## Requirements

- The checklist is a card above the existing settings form on `/Admin/Authentication`. It is not a
  separate page and not a multi-step flow.
- Items are computed on the server from current state, not stored as a to-do list. First set:
  - **New passkey accounts are open to anyone.** `AllowNewPasskeyAccounts` is on (task 553).
  - **Microsoft 365 is configured but not offered.** `Microsoft365` is listed in
    `SignInOptions:Methods` and `EntraSignInEnabled` is off.
  - **Microsoft 365 is offered but no tenant is accepted.** `EntraSignInEnabled` is on, the mode is
    `Restricted`, and the accepted list is empty, so every sign-in is refused.
  - **Any Microsoft 365 account in an accepted tenant can create an account.**
    `EntraAllowBootstrap` is on.
  - **Any Microsoft 365 tenant is accepted.** The mode is `Any`.
- Each item has two ways to leave the list:
  - Its condition is no longer true (the administrator changed the setting).
  - The administrator marks it "this is intended". That is stored per item on the site settings
    row, by a stable item id. Recording who marked it is not required. An item marked intended comes back if
    its condition goes away and later returns.
- When no items remain the card is not rendered. No empty "all done" card.
- Item text is one sentence on what the state means for who can get in. No setting names in the
  visible text.
- The read is part of the existing site-settings query, or a sibling query under
  `features/settings/` with the same `settings.read` permission. Marking an item intended needs
  `settings.write`.
- Every interaction is a TimeWarp.State action. Styling follows `tw-blazor-css-strategy`.
- A new item is one entry in one place on the server: id, condition, text. Adding one does not
  touch the page.
- `web-spa/wwwroot/auth.md` mentions the checklist in the "Configured vs enabled" section.
- If the "intended" store adds a column to `SiteSettings`, that is a `TimeWarp.Identity` package
  change: migration, version and platform pins in the same commit.

## Tests

Jaribu and Shouldly, integration over the real handlers and store:

- Each item appears when its condition holds and is absent when it does not.
- Marking an item intended removes it; clearing and re-creating the condition brings it back.
- A caller without `settings.read` gets no checklist; without `settings.write` cannot mark.
- Page test: the card renders with items, and is absent with none.

## Checklist

- [x] Item catalog and evaluation on the server
- [x] "Intended" marks stored on site settings (migration if needed)
- [x] Query and command contracts, handlers
- [x] Card on `/Admin/Authentication`, state actions, CSS
- [x] Tests above
- [x] `auth.md`
- [x] `dev build`, `dev template-smoke`, `ganda repo audit`; version and pins if the package changed

## Review

- Round 1: open M1, M2, M3, M4. Fix pass applied on this id. See `review/round-1/merged.md`.
- Round 2: Done
- Round 3: open N2. Fix pass applied on this id (comment only). See `review/round-3/merged.md`.
- Round 4: Done
## Notes

- Source: Steven 2026-12-02, "have the first account admin go through a procedure so that it has
  a little better user experience out of the box".
- A checklist was chosen over a wizard because a wizard runs once and is gone, and closing
  registration should not depend on someone remembering.
- This task only reports and acknowledges state. It does not change how settings get their first
  values; that is task 555.

## Depends on

- 553

## Results

The checklist is one catalog on the server. A row shows while its condition holds and its id is not stored on the site-settings row. Get and Update drop stored ids whose conditions are false, so a returning state shows the row again. Marking intended is `PUT api/settings/authentication-setup/{ItemId}/intended` and needs `settings.write`. The card is the stored list on `/Admin/Authentication`. It is omitted when that list is empty.

`SiteSettings.AuthenticationSetupIntendedItemIds` is a jsonb column (`AddSiteSettingsAuthenticationSetupIntended`). TimeWarp.Identity and the platform pins are `2.0.0-beta.36`. `TimeWarp.Contracts` stays `2.0.0-beta.35`.

A roleless human is still Member, and Member has `settings.read`. The denied caller is a later account on a role that grants `profile.read` only. The first registration stays the bootstrap administrator, so that test registers a throwaway account first.

Screenshots from the isolated AppHost (`aspire start --isolated`), after the first passkey account (administrator) opened `/Admin/Authentication`:

- [evidence/authentication-page.png](evidence/authentication-page.png) — the page, checklist above the form.
- [evidence/setup-checklist-point.png](evidence/setup-checklist-point.png) — each point: one sentence, the control it links to, and "This is intended".
- [evidence/admin-authentication.png](evidence/admin-authentication.png) — the earlier in-process capture of the same card. The master worktree's AppHost already holds port 22124.

Fix pass for review round 1. The checklist sentence href is the page path plus the fragment (`Admin/Authentication#id`). `<base href="/">` resolves a bare `#id` to `/#id`, and `blazor.web.js` 11.0.0 treats the different pathname as a route change. A click on the live page stayed on `/Admin/Authentication` and scrolled to the control.

The bootstrap row and the any-organization row also require `EntraSignInEnabled`. That is narrower than the task list, which names only `EntraAllowBootstrap` and the Any mode. The sentences say a Microsoft 365 account can sign in or create an account, and those claims are false while Microsoft 365 sign-in is not offered. On the captured page, bootstrap was checked, Offer Microsoft 365 sign-in was unchecked, and the only row was the passkey sentence.

`UpdateSiteSettings.Handler` takes `IOptions<SignInOptions>` as a required argument. The page rule for the sentence keeps only the flex sizing; color and wrapping stay on `SetupChecklistPoint`.

- [evidence/authentication-page.png](evidence/authentication-page.png) route `/Admin/Authentication`, recaptured after the fix.
- [evidence/setup-checklist-point.png](evidence/setup-checklist-point.png) route `/Admin/Authentication`, the sentence still styled as a link.

### How to validate

Smoke: create the first passkey account, open `/Admin/Authentication`, and read the card above the form. The sentence is a link whose href is `Admin/Authentication#setup-allow-new-passkey-accounts`. Click it. The address stays on `/Admin/Authentication` and the passkey control comes into view. With Offer Microsoft 365 sign-in unchecked, the card does not say that anyone in an accepted organization can create an account, even when Allow first-time Microsoft 365 bootstrap is checked. Click "This is intended". The card leaves. Turn new passkey accounts back on. The sentence returns.

Expect: the card names who can get in, in one sentence, and the link scrolls to the control on this page. Microsoft 365 sentences appear only while Microsoft 365 sign-in is offered. The card is absent when nothing is left to decide. There is no empty "all done" card.

- `./bin/dev build` — passed (0 warnings, 0 errors).
- `./bin/dev test source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs` — passed, 11 tests. Standalone runfile. The first run failed `IDE0007` on an explicit `Guid`; the retry after `var` passed.
- `./bin/dev test source/container-apps/web/features/settings/update-site-settings/update-site-settings-tests.cs` — passed, 14 tests. Standalone runfile.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` — passed, 9 tests. Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs the project.
- `ganda repo audit` — passed, 43 checks, 0 failed. Warning: `vscode-window-icon` (pre-existing, not a failure).

Recorded before the round-1 fix pass, at commit fd713aedc. The fix delta does not touch these areas. Restored by the round-2 review (N1):

- `./bin/dev test source/container-apps/web/features/settings/get-site-settings/get-site-settings-tests.cs` — passed. Standalone runfile.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/settings/authentication-setup-checklist-endpoint-tests.cs` — passed, 3 tests, after the denied caller was given a role without `settings.read`. Not a standalone runfile; CI runs the project.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/identity-model-mapping-tests.cs` — passed, 6 tests. Not a standalone runfile; CI runs the project.
- `./bin/dev check-version` — passed. Source `2.0.0-beta.36` is two prerelease increments ahead of published `2.0.0-beta.34` (beta.35 was not released). Exit 0, safe to release.
- `./bin/dev template-smoke` — succeeded. Generated Jaribu aggregators 518/518, 9/9, and 18/18.

CI on PR #739 failed `web-spa-integration-tests`: `Enumerate_Expected_Names` did not list `SiteSettings.MarkAuthenticationSetupIntended`. The roster now includes that catalog action.

- `./bin/dev build` — passed (0 warnings, 0 errors).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/action-catalog-tests.cs` — passed, 10 tests (`ActionCatalog_.ActionCatalog_Should`). Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs the project.
- `ganda repo audit` — passed, 44 checks, 0 failed.

Fix pass for review round 3. N2 was a comment. `MarkAuthenticationSetupIntended` Design said the handler ignores an id that is not on the checklist. The handler returns 400 `NotOnChecklist` and leaves the row unchanged, which the problems Design and the runfile already say. The contract Design now says the same: an unknown id, or one whose condition is false, gets 400 (`NotOnChecklist`) and leaves the row unchanged. No page file changed, so the existing evidence still shows the card.

- `./bin/dev build` — passed (0 warnings, 0 errors).
- `./bin/dev test source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs` — passed, 11 tests. Standalone runfile (`#if !JARIBU_MULTI`).
- `ganda repo audit` — passed, 44 checks, 0 failed, 0 warnings.

### Review disposition

- Rounds: 4. Roster: general only (round 1 effort 3, round 2 effort 2, round 3 effort 3, round 4 effort 1).
- Final counts (round 4): bug 0 open / 2 fixed / 0 wontfix; suggestion 0 / 0 / 0; nit 0 open / 4 fixed / 0 wontfix.
- Disposition: `clean`. M1–M4 were fixed in d165e2b66 and N1 in the kitchen (round 2). The CI roster fix (`76ec0d559`) is correct and has no finding. N2 (the Mark contract Design region said an unknown id is ignored) was fixed in 256c3bbfc, and round 4 verified it against the handler, the problems Design region, and the runfile.
- Paths: `review/review-framework.md`, `review/round-4/merged.md`, `review/disposition.md`.

## Session

- Created: e88c2717-b6a6-4937-98b3-0bb332150619 (2026-12-02)
- Implemented the checklist, the identity column, and the page card (2026-12-02). The new runfile does not copy the neighbour `NoWarn` list; the test names have no underscores so CA1707 does not fire.
- The commit attest failed `runfile-executable` on `mark-authentication-setup-intended-tests.cs` (shebang, mode 644). Set the executable bit.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T09:26:58Z
- Evidence gate: captured `authentication-page.png` and `setup-checklist-point.png` with playwright-cli against the isolated AppHost (web-server `http://localhost:43883`). No product file changed, so the build, test, and audit gates were not run again.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T09:35:37Z
- Review round 1 (2026-12-02): review oracle (claude, model claude-opus-5-5), effort 3, roster general. 4 open: M1 bug (the checklist link `href="#anchor"` resolves against `<base href="/">` and goes to Home), M2 bug (the bootstrap and any-organization rows show while Microsoft 365 is not offered), M3 nit, M4 nit. Fix pass requested. See `review/round-1/merged.md`. Viewed evidence/authentication-page.png and evidence/setup-checklist-point.png.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 84751fa2-cfde-4d65-bb76-6879f873ce57, max-turns 200, artifacts general.md, merged.md — 2026-12-02T09:39:24Z
- Fix pass for review round 1 (2026-12-02): M1 page-path href, M2 offer gate on the bootstrap and any-organization rows, M3 required SignInOptions, M4 flex-only page rule. Recaptured the two evidence shots against the isolated AppHost (web-server `http://localhost:36849`). Ingress did not start; the SPA was served by web-server.
- Review round 2 (2026-12-02): review oracle (claude, model claude-opus-5-5), effort 2, roster general, scope d165e2b66. M1–M4 verified fixed. N1 nit (fix pass dropped earlier gate lines from `## Results`) was fixed by the reviewer in the kitchen, with the lines restored from fd713aedc. Disposition `clean`, 0 open. No gates run and no targeted command. Viewed evidence/authentication-page.png and evidence/setup-checklist-point.png. See `review/round-2/merged.md` and `review/disposition.md`.
- CI fix (2026-12-02): PR #739 `ci (integration)` run 46856596900 failed `web-spa-integration-tests` (`Enumerate_Expected_Names`). `SiteSettings.MarkAuthenticationSetupIntended` is a catalog action and was missing from the expected roster. https://github.com/TimeWarpEngineering/timewarp-architecture/pull/739
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T13:28:14Z
- Review round 3 (2026-12-02): review oracle (claude, model claude-opus-5-5), effort 3, roster general, scope `d165e2b66..0fea71bea` plus a new pass over the branch diff. The CI roster fix `76ec0d559` is correct. M1–M4 and N1 are still fixed. 1 open: N2 nit (the Mark contract's Design region says an id not on the checklist is ignored, but the handler returns 400 `NotOnChecklist`). Fix pass requested. No gates run and no targeted command. Viewed evidence/authentication-page.png and evidence/setup-checklist-point.png. See `review/round-3/merged.md`.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2b857c76-c35a-44b3-ac02-f807095101b7, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-02T13:30:51Z
- Fix pass for review round 3 (2026-12-02): N2 comment only. The Mark contract Design region now says an unknown id, or one whose condition is false, gets 400 (`NotOnChecklist`) and leaves the row unchanged. Build, the mark-intended runfile (11 tests), and `ganda repo audit` (44 checks) passed. No page file changed.
- Review round 4 (2026-12-02): review oracle (claude, model claude-opus-5-5), effort 1, roster general, scope `0fea71bea..256c3bbfc`. N2 verified fixed. No new findings. Disposition `clean`, 0 open. No gates run and no targeted command. Viewed evidence/authentication-page.png and evidence/setup-checklist-point.png. See `review/round-4/merged.md` and `review/disposition.md`.

## Parked

2026-12-02 at merge: PR #739 CI is red; refusing merge. check 'ci (integration)' (run 46856596900) concluded failure; check 'ci' (run 46856596900) concluded failure.

```text
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5602836Z info: Microsoft.AspNetCore.Routing.EndpointMiddleware[1]
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5602990Z       Executed endpoint 'HTTP: GET /openapi/{documentName}.json'
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5603112Z info: Microsoft.AspNetCore.Hosting.Diagnostics[2]
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5603458Z       Request finished HTTP/1.1 GET http://localhost/openapi/v1.json - 200 - application/json;charset=utf-8 82.3522ms
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5604586Z ^[[m/home/runner/work/timewarp-architecture/timewarp-architecture/tests/container-apps/web/web-server-integration-tests/bin/Release/net11.0/web-server-integration-tests.dll (net11.0|x64) ^[[32mpassed^[[m [^[[32m+519^[[m/^[[31mx0^[[m/^[[33m?0^[[m] ^[[90m(1m 32s 924ms)^[[m
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5604595Z 
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5604703Z   In process file artifacts produced:
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5605111Z     - /home/runner/work/timewarp-architecture/timewarp-architecture/artifacts/coverage/web-server-integration-tests/coverage.cobertura.xml
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5605120Z 
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5605244Z ^[[32mTest run summary: Passed!
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5605338Z ^[[m  total: 519
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5605411Z   failed: 0
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5605509Z ^[[32m  succeeded: 519
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5605598Z ^[[m  skipped: 0
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5605684Z   duration: 1m 42s 297ms
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5605687Z 
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5605991Z Project                       Group        Result  Duration  Port base
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5606220Z api-jaribu-tests              integration  ^[[32mpassed^[[0m     18.3s  27500
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5606460Z api-server-integration-tests  integration  ^[[32mpassed^[[0m     45.0s  26000
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5606667Z aspire-tests                  integration  ^[[32mpassed^[[0m     61.7s  27500
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5606888Z web-infrastructure-tests      integration  ^[[32mpassed^[[0m     87.1s  29000
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5607100Z web-jaribu-tests              integration  ^[[32mpassed^[[0m     59.9s  30500
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5607325Z web-server-integration-tests  integration  ^[[32mpassed^[[0m    103.6s  26000
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5607555Z web-spa-integration-tests     integration  ^[[31mFAILED^[[0m     54.9s  29000
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5607798Z yarp-integration-tests        integration  ^[[32mpassed^[[0m     18.0s  30500
ci (integration)	Run CI pipeline	2026-12-02T11:47:28.5607889Z 7 of 8 projects passed.
ci (integration)	Run CI pipeline	2026-12-02T11:47:29.2877759Z ##[error]Process completed with exit code 1.
ci	All CI groups passed	﻿2026-12-02T11:47:37.7441002Z ##[group]Run Write-Host "classify: $env:CLASSIFY_RESULT ci-group: $env:GROUP_RESULT pack-only: $env:PACK_RESULT"
ci	All CI groups passed	2026-12-02T11:47:37.7444096Z ^[[36;1mWrite-Host "classify: $env:CLASSIFY_RESULT ci-group: $env:GROUP_RESULT pack-only: $env:PACK_RESULT"^[[0m
ci	All CI groups passed	2026-12-02T11:47:37.7446611Z ^[[36;1mif ($env:CLASSIFY_RESULT -ne 'success') { exit 1 }^[[0m
ci	All CI groups passed	2026-12-02T11:47:37.7448567Z ^[[36;1mif ($env:GROUP_RESULT -ne 'success' -and $env:GROUP_RESULT -ne 'skipped') { exit 1 }^[[0m
ci	All CI groups passed	2026-12-02T11:47:37.7450872Z ^[[36;1mif ($env:PACK_RESULT -ne 'success' -and $env:PACK_RESULT -ne 'skipped') { exit 1 }^[[0m
ci	All CI groups passed	2026-12-02T11:47:37.7479797Z shell: /usr/bin/pwsh -command ". '{0}'"
ci	All CI groups passed	2026-12-02T11:47:37.7481399Z env:
ci	All CI groups passed	2026-12-02T11:47:37.7482343Z   CLASSIFY_RESULT: success
ci	All CI groups passed	2026-12-02T11:47:37.7483428Z   GROUP_RESULT: failure
ci	All CI groups passed	2026-12-02T11:47:37.7484441Z   PACK_RESULT: skipped
ci	All CI groups passed	2026-12-02T11:47:37.7485421Z ##[endgroup]
ci	All CI groups passed	2026-12-02T11:47:41.3284464Z classify: success ci-group: failure pack-only: skipped
ci	All CI groups passed	2026-12-02T11:47:41.4607007Z ##[error]Process completed with exit code 1.
```
