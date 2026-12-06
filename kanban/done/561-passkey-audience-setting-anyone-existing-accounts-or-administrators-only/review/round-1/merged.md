# Round 1 — merged findings
**Date:** 2026-12-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Each file below was opened and judged as a product page: title against the content, placement, and copy.

- `evidence/time-warp-page.png` — Home. The title TimeWarp.Architecture matches the welcome card and the Built with list. The shell, search, Ask Akili, and footer are in their usual places. Admin is in the nav and the footer, which matches the evidence note that this principal is the administrator. The account chip reads Member, the same display name as the other signed-in shots. No broken layout and no stray passkey banner.
- `evidence/authentication-page.png` — Admin Authentication, scrolled to the passkey sections. Passkey prompt shows Soft (dismissible banner). Who can use passkeys sits in its own section with three plain sentences. Anyone is selected. Existing accounts is available. Administrators only is disabled, and the reason under the group says to offer Microsoft 365 sign-in first. The section title matches the choice. Cancel and Save authentication settings sit at the bottom of the form.
- `evidence/settings-page.png` — Title Settings matches the Passkeys card. The signed-in line names a TimeWarp account. The passkey is listed with Rename and Revoke. Revoke is held by the existing last-credential sentence, and Create a passkey plus Add an existing passkey are on the card, so that sentence still has an action on the page. This is the administrator under Anyone.
- `evidence/add-passkey-prompt.png` — Home again, title TimeWarp.Architecture matching the same welcome content. The nav has Home and External and no Admin section, so this is the non-administrator. There is no add-passkey banner. The evidence note says this environment cannot create the Microsoft 365-linked account the banner needs, and `PasskeySoftPrompt` tests cover the hide when `CanAddPasskey` is false. As a page, the copy and placement are the normal home shell.
- `evidence/sign-in-choices.png` — Title Sign in. One primary button, Sign in with a passkey. No Create account line. That is ExistingAccounts. The card is centered under the mark, with no extra chrome.
- `evidence/login-page.png` — Title Sign in. Sign in with a passkey, then Don't have an account? and Create account. That is Anyone. Same placement as the other login card.
- `evidence/login-page-administrators-only.png` — Title Sign in. There is no passkey button. The card leads with Use your Microsoft 365 work account, then Microsoft 365 sign-in is not available, then a subordinate Administrator sign-in control. The evidence note says Microsoft 365 is not configured here and AdministratorsOnly was written straight into the isolated database. The save path refuses that combination (`PasskeyAudienceRules.CanSave`, 400). The render test `Render_Only_An_Administrator_Link_Under_AdministratorsOnly` pins the card the task specifies when Microsoft 365 is offered: the work-account lead, a primary Continue with Microsoft 365 button, and Administrator sign-in under it. The two sentences in this shot are the existing empty-offer pair, with the administrator link added. They are not a defect in the page the task requires.
- `evidence/settings-page-non-administrator.png` — Title Settings. The passkey is listed with Rename and Revoke. Create a passkey and Add an existing passkey are absent. Revoke stays held by the existing last-credential sentence, because this is the only credential and an agent key still counts toward that rule. The task asks for the list, rename, and remove to remain, and for the add buttons to stay off. The page does that.
