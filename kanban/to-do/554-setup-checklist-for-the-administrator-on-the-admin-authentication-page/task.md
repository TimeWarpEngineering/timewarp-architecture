# Setup checklist for the administrator on the admin authentication page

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

- [ ] Item catalog and evaluation on the server
- [ ] "Intended" marks stored on site settings (migration if needed)
- [ ] Query and command contracts, handlers
- [ ] Card on `/Admin/Authentication`, state actions, CSS
- [ ] Tests above
- [ ] `auth.md`
- [ ] `dev build`, `dev template-smoke`, `ganda repo audit`; version and pins if the package changed

## Notes

- Source: Steven 2026-12-02, "have the first account admin go through a procedure so that it has
  a little better user experience out of the box".
- A checklist was chosen over a wizard because a wizard runs once and is gone, and closing
  registration should not depend on someone remembering.
- This task only reports and acknowledges state. It does not change how settings get their first
  values; that is task 555.

## Depends on

- 553

## Session

- Created: e88c2717-b6a6-4937-98b3-0bb332150619 (2026-12-02)
