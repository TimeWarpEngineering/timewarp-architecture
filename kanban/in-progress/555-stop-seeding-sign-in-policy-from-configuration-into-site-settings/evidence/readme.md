# Evidence

Shot by `tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs` against in-process Web.Server (user secrets stripped, no AppHost), with `Authentication:Entra:ClientId` set, `Authentication:Entra:TenantId` = `11111111-2222-3333-4444-555555555555`, and no site settings row.

- evidence/login-page.png route /Login principal anonymous (no account exists yet) look at passkey sign-in and Continue with Microsoft 365 both offered with no SignInOptions:Methods key
- evidence/authentication-page.png route /Admin/Authentication principal first passkey account (Administrator) look at the offered-by-default checklist row, Offer Microsoft 365 checked and bootstrap unchecked by default, the home tenant row "Home tenant from configuration. Always accepted." with no Remove button, and no drift banner
