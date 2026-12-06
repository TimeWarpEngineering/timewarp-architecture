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

<!-- none -->

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Both files were opened and judged as product pages (title against the content, placement, and copy). The authentication frame was also cropped (`ffmpeg` crop of the lower and middle bands) to read the tenant row and the bottom of the form.

- `evidence/login-page.png` (1280×900, `/Login`, no account yet). The card title is "Sign in", and the card is only sign-in actions. "Sign in with a passkey" is the filled primary button. "Continue with Microsoft 365" is the outline secondary button. "Don't have an account?" and "Create account" sit under a divider. The TimeWarp mark is above the card, the card is centered, and there is no drift banner and no configuration key on the page. The title, the offer, and the copy agree.

- `evidence/authentication-page.png` (1280×1500, `/Admin/Authentication`, first passkey account). The page title is "Authentication" and the breadcrumb is Home / Authentication. The setup checklist is the first block: "Anyone can create an account with a passkey, without Microsoft 365." and "Microsoft 365 sign-in is offered because this app is wired to it, not because anyone chose to offer it.", each a link to its control with "This is intended" on the right. "Offer Microsoft 365 sign-in" is checked and "Allow first-time Microsoft 365 bootstrap" is not. The accepted-tenant list has one row, `11111111-2222-3333-4444-555555555555`, with "Home tenant from configuration. Always accepted." in place of Remove. The same id also appears once above the form as "App registration tenant", which is the wiring line, not a second accepted-tenant row. The help under the list says Restricted mode accepts that home tenant plus the listed tenants, and that the home tenant is `Authentication:Entra:TenantId` and is changed in configuration. There is no drift banner. The domain and tenant-id boxes are placeholders (`contoso.com`, `Tenant id`). The frame ends at the passkey audience choices and the shell footer; Cancel and Save follow that section in the form and are below this frame. The shell name "Member" is the create-if-missing profile default, and the footer version is the assembly version.
