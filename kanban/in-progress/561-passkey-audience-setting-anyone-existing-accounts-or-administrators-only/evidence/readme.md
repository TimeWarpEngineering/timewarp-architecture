# Evidence for task 561

Captured with playwright-cli and a CDP virtual authenticator against an isolated AppHost
(`aspire start --isolated`, web-server `http://localhost:34641`). The AppHost was stopped afterwards.
The administrator is the first passkey account. The non-administrator is a second passkey account
(Member only). Microsoft 365 is not configured in this environment, so `AdministratorsOnly` was set
directly in the isolated database for the two shots that need it.

- evidence/authentication-page.png route /Admin/Authentication principal administrator look at the "Who can use passkeys" section: three sentences, Anyone selected, Administrators only disabled with the reason beneath it
- evidence/settings-page.png route /Settings principal administrator look at Create a passkey and Add an existing passkey under the passkey list (audience Anyone)
- evidence/settings-page-non-administrator.png route /Settings principal non-administrator (Member) under AdministratorsOnly look at the passkey still listed with Rename and Revoke, and no Create or Add existing buttons
- evidence/login-page.png route /Login principal anonymous under Anyone look at Sign in with a passkey and Create account
- evidence/sign-in-choices.png route /Login principal anonymous under ExistingAccounts (saved from the Authentication page) look at Sign in with a passkey and no Create account
- evidence/login-page-administrators-only.png route /Login principal anonymous under AdministratorsOnly look at no passkey button, the work-account lead, and the small Administrator sign-in link
- evidence/time-warp-page.png route / principal administrator look at the page shell (TimeWarpPage) rendering normally with the Admin navigation
- evidence/add-passkey-prompt.png route / principal non-administrator (Member) under AdministratorsOnly look at the page with no add-passkey banner; the banner itself needs a Microsoft 365-linked account, which this environment cannot create, and its hide rule is covered by PasskeySoftPrompt tests
