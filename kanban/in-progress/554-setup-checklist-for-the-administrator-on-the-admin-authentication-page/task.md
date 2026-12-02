# Setup checklist for the administrator on the admin authentication page

## Goal (implementer restatement)

The first administrator should see, on `/Admin/Authentication`, which sign-in choices are still open. I will put a checklist card above the existing settings form. The server computes the rows from the live site settings and from whether Microsoft 365 is listed as a sign-in method. The first five rows are: anyone can create an account with a passkey; Microsoft 365 is wired up but nobody can use it; Microsoft 365 is offered but every sign-in is refused until an organization is accepted; anyone in an accepted Microsoft 365 organization can create an account; a Microsoft 365 account from any organization can sign in. Each row is one plain sentence, with no setting names, and a link to the control that changes it. A row leaves when that state is no longer true, or when the administrator marks it intended. The mark is a stable item id stored on the site-settings row. It hides the row only while the same state remains; when the state goes away the mark is dropped, so the row comes back if the state returns. When no rows remain, the card is not rendered. The list rides the existing site-settings read (`settings.read`). Marking is its own command (`settings.write`) and a TimeWarp.State action. One catalog entry — id, condition, sentence, and the control's anchor — adds a later row without a page change. `auth.md` mentions the checklist in "Configured vs enabled". The new column is a TimeWarp.Identity change, so the migration, the package version, and the platform pins land together.

Acceptance: each row appears only while its condition holds; marking it intended removes it; clearing that condition and bringing it back shows the row again; a caller without `settings.read` gets no checklist and a caller without `settings.write` cannot mark; the page shows the card when rows exist and omits it when none do.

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

### How to validate

Smoke: create the first passkey account, open `/Admin/Authentication`, and read the card above the form. Click "This is intended". The card leaves. Turn new passkey accounts back on. The sentence returns.

Expect: the card names who can get in, in one sentence, and points at the control. It is absent when nothing is left to decide. There is no empty "all done" card.

- `./bin/dev build` — passed (0 warnings, 0 errors), including the migration.
- `./bin/dev test source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs` — passed, 11 tests. Standalone runfile.
- `./bin/dev test source/container-apps/web/features/settings/get-site-settings/get-site-settings-tests.cs` — passed. Standalone runfile.
- `./bin/dev test source/container-apps/web/features/settings/update-site-settings/update-site-settings-tests.cs` — passed. Standalone runfile.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` — passed, 9 tests. Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs the project.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/settings/authentication-setup-checklist-endpoint-tests.cs` — passed, 3 tests, after the denied caller was given a role without `settings.read`. Not a standalone runfile; CI runs the project.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/identity-model-mapping-tests.cs` — passed, 6 tests. Not a standalone runfile; CI runs the project.
- `./bin/dev check-version` — passed. Source `2.0.0-beta.36` is two prerelease increments ahead of published `2.0.0-beta.34` (beta.35 was not released). Exit 0, safe to release.
- `ganda repo audit` — passed, 43 checks, 0 failed. Warning: `vscode-window-icon` (pre-existing, not a failure).
- `./bin/dev template-smoke` — succeeded. Generated Jaribu aggregators 518/518, 9/9, and 18/18.

## Session

- Created: e88c2717-b6a6-4937-98b3-0bb332150619 (2026-12-02)
- Implemented the checklist, the identity column, and the page card (2026-12-02). The new runfile does not copy the neighbour `NoWarn` list; the test names have no underscores so CA1707 does not fire.
- The commit attest failed `runfile-executable` on `mark-authentication-setup-intended-tests.cs` (shebang, mode 644). Set the executable bit.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T09:26:58Z
- Evidence gate: captured `authentication-page.png` and `setup-checklist-point.png` with playwright-cli against the isolated AppHost (web-server `http://localhost:43883`). No product file changed, so the build, test, and audit gates were not run again.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T09:35:37Z
