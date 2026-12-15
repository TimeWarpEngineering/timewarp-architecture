# Round 1 — merged findings
**Date:** 2026-12-15
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No issues were raised.

## Duplicates / conflicts

- Single reviewer. Nothing to collapse.

## Evidence

Viewed both screenshots as product pages (title against the content, placement, and copy).

- `evidence/admin-setup.png`. Title is Setup. The nav item Setup is first under Admin and is the current page; Roles, Principals, Feedback review, Authentication, and AI follow. The body is one card with two linked sentences and a "This is intended" button on each: "Anyone can create an account with a passkey, without Microsoft 365." and "Microsoft 365 sign-in is offered because this app is wired to it, not because anyone chose to offer it." Those are the two catalog rows that are open for a wired host with passkeys open to anyone, Microsoft 365 offered, bootstrap off, a home tenant, and restricted tenant acceptance. There is no settings editor and no extra row. The space under the card is the short list in the app shell.

- `evidence/admin-authentication.png`. Title is Authentication. Setup stays in the nav and is not selected; Authentication is. The body is the policy editor. There is no checklist card, no "This is intended", and no setup row above the form. The first lines are the app registration tenant and "Microsoft 365 sign-in policy". Offer Microsoft 365 sign-in is checked, first-time bootstrap is off, accepted tenants is "Only these tenant ids" with the home tenant and no remove, and passkeys are open to anyone. That agrees with the two open rows on Setup. The capture is a full-page shot, so it starts at the title and does not show scroll position.
