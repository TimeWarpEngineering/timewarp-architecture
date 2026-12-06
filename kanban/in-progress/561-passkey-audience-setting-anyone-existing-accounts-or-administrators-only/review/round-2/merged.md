# Round 2 — merged findings
**Date:** 2026-12-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings. Round 1 raised none, so there are no prior `M#` ids to carry.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Each file below was opened and judged as a product page: title against the content, placement, and copy.

- `evidence/time-warp-page.png` — Home. The title TimeWarp.Architecture matches the welcome card and the Built with list. Search, Ask Akili, the shell, and the footer sit in their usual places. Admin is in the nav and the footer, which matches an administrator. The account chip reads Member. No add-passkey banner.
- `evidence/authentication-page.png` — Admin Authentication, scrolled to the passkey sections. Authentication is the selected nav item. Passkey prompt is Soft (dismissible banner). Who can use passkeys is its own section with three plain sentences. Anyone is selected. Existing accounts is available. Administrators only is disabled, and the reason under the group says to offer Microsoft 365 sign-in first. Cancel and Save authentication settings sit at the bottom of the form.
- `evidence/settings-page.png` — Title Settings matches the Passkeys card. The signed-in line names a TimeWarp account. The passkey is listed with Rename and Revoke. Revoke is held by the existing last-credential sentence, and Create a passkey plus Add an existing passkey are on the card. This is the administrator under Anyone.
- `evidence/add-passkey-prompt.png` — Home again. The title TimeWarp.Architecture matches the same welcome content. The nav has Home and External and no Admin section, and the footer has Settings without Admin, so this is the non-administrator. There is no add-passkey banner. The evidence note says this environment cannot create the Microsoft 365-linked account the banner needs, and the hide when `CanAddPasskey` is false is covered by `PasskeySoftPrompt` tests. As a page, the copy and placement are the normal home shell.
- `evidence/sign-in-choices.png` — Title Sign in. One primary button, Sign in with a passkey. No Create account line. That is ExistingAccounts. The card is centered under the mark.
- `evidence/login-page.png` — Title Sign in. Sign in with a passkey, then Don't have an account? and Create account. That is Anyone. Same placement as the other login card.
