# Move the administrator setup checklist to its own page

## Description

A new instance's administrator should walk open configuration and validation on one Setup page. Today that walk is a card at the top of `/Admin/Authentication` (task 554). The card is the first thing on the policy editor, and every row is a sign-in choice, so a rollout has to be found under Authentication and a person who came to edit a tenant has to get past it.

Move the checklist to `/Admin/Setup`. Authentication goes back to being the policy editor. The page stays in the admin nav after the list is clear. The six existing rows move with it. The catalog grows a page path and a dismissable flag so a later row can point at another admin page, or stay until its condition clears, without another move of the page.

## Propagation

likely

## Goal (implementer restatement)

`/Admin/Setup` is the administrator's checklist. It renders the server's setup rows, each a sentence linking to the control that changes that state. A dismissable row has "This is intended". A row that is not dismissable has no button and cannot be stored as intended. An empty list shows "Nothing is waiting." `/Admin/Authentication` no longer renders the checklist. The six task-554 rows stay dismissable and still point at controls on Authentication. No new product row is added.

Acceptance: the Setup page is the only place the checklist renders; Authentication has no checklist section; each existing row links to `Admin/Authentication#<anchor>`; "This is intended" still hides a dismissable row only while that state remains; a non-dismissable id is refused with 400 and is not stored; an empty list shows "Nothing is waiting." and no button.

## Requirements

- New navigable page `/Admin/Setup` beside Authentication, under `features/admin/site-settings/pages/`. Title `Setup`. `[Nav(NavGroup.Admin, Order = 0)]` so it is the first Admin item; Roles stays 1, Principals 2, Feedback 3, Authentication 4, AI 5. Policy `settings.write`, same gate as Authentication. `MarkAuthenticationSetupIntended` is an agent action on this page and leaves Authentication.
- The checklist section, its CSS, and "This is intended" move here. `data-qa` values are `SetupChecklist`, `SetupChecklistItem`, and `SetupChecklistIntended`. An empty list still renders the page: one sentence, `Nothing is waiting.` No button. The page does not repeat the settings editors, does not redirect, and is not a wizard.
- `/Admin/Authentication` no longer renders the checklist, in any state. The control element ids (`setup-passkey-audience`, `setup-offer-microsoft-365`, `setup-accepted-tenants`, `setup-allow-bootstrap`, `setup-tenant-mode`) stay on that page.
- Each catalog entry gains the route of the control and whether the row may be marked intended. The wire item carries both, so the page does not switch on the id. The six existing rows use `/Admin/Authentication` and are dismissable. Their sentences and conditions stay as they are.
- The sentence href is the page path plus the fragment, with the leading slash trimmed (`Admin/Authentication#setup-passkey-audience`). A bare `#id` resolves against `<base href="/">` and leaves the page (task 554, review round 1 M1). `SetupChecklistPoint` already builds that href from `PagePath` and `Anchor`; the path comes from the item.
- "This is intended" is shown only when the item is dismissable. The mark command refuses an id whose entry is not dismissable: 400, and the stored ids are unchanged. The same 400 already covers an unknown id or one whose condition is false (`NotOnChecklist`).
- Do not add a production row for AI, brand, public origin, or any other area. Do not rename `AuthenticationSetupChecklist`, `AuthenticationSetupChecklistItem`, `MarkAuthenticationSetupIntended`, its route, or `AuthenticationSetupIntendedItemIds`. A later area reuses the page path and the flag.
- `wwwroot/auth.md` says the checklist is on `/Admin/Setup` and that Authentication is the policy editor. A row that is not dismissable stays until its condition clears.

## Checklist

- [x] `/Admin/Setup` page, nav order 0, `settings.write`, mark action moved off Authentication
- [x] Checklist section and CSS removed from Authentication; control anchors remain
- [x] Catalog and wire item carry page path and dismissable; six existing rows unchanged in text and condition
- [x] Mark refuses a non-dismissable id with 400 and does not store it
- [x] Tests: rows render on Setup and nowhere on Authentication; empty list shows "Nothing is waiting."; a non-dismissable item has no button; mark still hides and restores a choice row; existing anchor ids remain on Authentication
- [x] `auth.md`
- [x] `dev build`, the touched test projects, `dev template-smoke` (`ganda repo audit` is the walk's host audit step)

## Results

The administrator setup checklist moved from the top of `/Admin/Authentication` to its own page, `/Admin/Setup`. It is the first Admin item (nav order 0) and is gated by `settings.write`. Each row is a sentence that links to the control that changes that state. The link goes through `RouteLink` (`RouteState.ChangeRoute`), because it now leads to another page. "This is intended" shows only on a dismissable row. When the list is empty, the page says "Nothing is waiting." and shows no button. Authentication is the policy editor again: no checklist in any state, and the five control anchor ids stay. The catalog entry and the wire item `AuthenticationSetupChecklistItem` now carry `PagePath` and `Dismissable`. The six existing rows point at `/Admin/Authentication`, are dismissable, and keep their sentences and conditions. `AuthenticationSetupChecklist.MarkIntended` refuses a row that is not dismissable with 400 `Cannot be marked intended` and stores nothing. `IntendedStillInEffect` drops a stored id for such a row. `MarkAuthenticationSetupIntended` is now an agent action on Setup instead of Authentication, and the agent page facts carry `dismissable`. One more change: when a site-settings snapshot is already in the store, Authentication fills its form from it before the fetch, so the anchor exists on the first render and the router can scroll to it. `wwwroot/auth.md` now describes the Setup page. No production row was added.

Gates (one run each on the committed tree):
- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test` with the seven files below, in one call. Six passed on the first run. The runfile failed to compile on IDE0007, was fixed, and was rerun alone: PASS (18 tests).
  - `source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs`: passed (18/18)
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/setup-page-render-tests.cs` (new): passed
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/application/command-palette-tests.cs`: passed
  - `tests/container-apps/web/web-spa-integration-tests/features/application/form-prefill-convention-tests.cs` (covers page action scopes, not edited): passed
  - `tests/container-apps/web/web-server-integration-tests/features/settings/authentication-setup-checklist-endpoint-tests.cs` (covers the mark endpoint, not edited): passed
  - `tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs`: passed
- `./bin/dev template-smoke`: PASS (default variant).
- `./bin/dev deps check`: not run; no package reference changed.
- Not run here: `action-catalog-tests.cs` needs the Aspire session fixture, and CI runs it. The action id `SiteSettings.MarkAuthenticationSetupIntended` is unchanged.

Evidence (see `evidence/readme.md`):
- [evidence/admin-setup.png](evidence/admin-setup.png): `/Admin/Setup` with two open rows
- [evidence/admin-authentication.png](evidence/admin-authentication.png): `/Admin/Authentication` with no checklist

### How to validate

Smoke: `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/setup-page-render-tests.cs tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs`

Expect:
- Setup renders `SetupChecklist` rows with `href="Admin/Authentication#setup-passkey-audience"`.
- A row that is not dismissable has no `SetupChecklistIntended` button.
- An empty list renders "Nothing is waiting.".
- Marking a row sends `MarkAuthenticationSetupIntended`, and the row leaves the page.
- Authentication renders no checklist, even when the response carries rows, and still has all five `setup-*` ids.
- The runfile's not-dismissable tests get 400 `Cannot be marked intended` with no stored id.
- The Playwright run clicks the Microsoft 365 row on `/Admin/Setup`, lands on `/Admin/Authentication#setup-offer-microsoft-365`, and finds no checklist there.

Manual: `dev run`, sign in as the first administrator, and open Admin → Setup. It is the first item. Click a sentence: it goes to that control on Authentication. Click "This is intended": the row goes away. Change that setting on Authentication and change it back: the row returns.

### Review

Round 1, effort 3, roster general. Counts: bug 0, suggestion 0, nit 0, all open 0. Disposition: clean. No wontfix and no escalation. The implementer restatement matches the task. Gates were not re-run; the recorded build, targeted tests, and template-smoke cover the change.

- Framework: `review/review-framework.md`
- Merged: `review/round-1/merged.md`
- Disposition: `review/disposition.md`

## Review

- Round 1: Done

## Notes

- Source: Steven 2026-12-15, looking at the Authentication page. The three open rows were inherited defaults (passkeys open to anyone, Microsoft 365 offered because the host wired it, account creation open to every accepted organization). He asked for a setup page that walks configuration and validation for a new instance, instead of a card under Authentication.
- Task 554 put the card on Authentication because every row was a sign-in choice and every anchor was on that page. That is still true of the six rows. The page move is so the next row does not have to live there.
- A choice stays dismissable, including "Microsoft 365 sign-in is offered, but every sign-in is refused until an organization is accepted." Passkey-only is a real policy. A validation row is one the administrator cannot mark intended. This task adds that flag and ships no such row.
- The intended-mark store, the conditions, and the way a returning state shows its row again stay as task 554 left them.

## Session

- Created: 10c11526-730b-41d5-aa69-3d3f7c3ea50e (2026-12-15)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 81e911f6-9e32-47e8-8845-a6685e76f338, max-turns 500, Done — 2026-12-15T03:16:33Z
- Review oracle: grok session 01a277b3-b74f-70f3-875d-5be71c4d188f (2026-12-15), effort 3, roster general, round 1, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a277b3-b74f-70f3-875d-5be71c4d188f, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-15T03:25:22Z
