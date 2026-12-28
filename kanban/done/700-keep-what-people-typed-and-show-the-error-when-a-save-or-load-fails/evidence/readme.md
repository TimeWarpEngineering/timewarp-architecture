Captured with Playwright CLI against this worktree's isolated Aspire app. A virtual passkey registered the first administrator. Browser routes supplied example data and returned 503 for the failed requests. For the nickname prompt, the credentials list simulated a linked Microsoft account before the second virtual passkey was created.

- evidence/add-passkey-prompt.png route /Profile principal local administrator look at the open nickname field after the refused rename covers AddPasskeyPrompt
- evidence/agent-links-page.png route /AgentLinks principal local administrator look at Expired, the checked permission and the one-day renewal choice covers AgentLinksPage
- evidence/ai-page.png route /Admin/AI principal local administrator look at the error and masked test key covers AiPage
- evidence/feedback-admin-item-page.png route /Admin/Feedback/11111111-2222-3333-4444-555555555555 principal local administrator look at the error and retained reply to the filer covers FeedbackAdminItemPage
- evidence/feedback-item-page.png route /Feedback/11111111-2222-3333-4444-555555555555 principal local filer look at the error and retained reply draft covers FeedbackItemPage
- evidence/feedback-list-page.png route /Feedback principal local filer look at the restored title after reload and the failure under Your filings covers FeedbackListPage, AuthenticationStateListener
- evidence/profile-page.png route /Profile principal local administrator look at the error and retained Ada Byron display name covers ProfilePage, FormPrefillScope
- evidence/role-edit-form.png route /Admin/Roles/11111111-2222-3333-4444-555555555555 principal local administrator look at the edited name Customer support after Save fails covers RoleEditForm
- evidence/roles-list-page.png route /Admin/Roles principal local administrator look at the failure in place of the table covers RolesListPage

Round 1 fixes used Playwright CLI and HTTP 503 responses. Settings used a local member. The other captures used an ephemeral PostgreSQL database and its first virtual passkey account. That account also received the Developer role through the local admin page for the Passkeys demo. The listener renders no markup. The authenticated session is visible on Passkeys, and the unavailable-session transition is covered by the listener regression.

- evidence/authentication-page.png route /Admin/Authentication principal local administrator look at Allow first-time Microsoft 365 bootstrap still checked after the failure covers AuthenticationPage
- evidence/principal-detail-page.png route /Admin/Principals/11111111-2222-3333-4444-555555555555 principal local administrator look at the checked Operator role after the error covers PrincipalDetailPage
- evidence/role-detail-page.png route /Admin/Roles/11111111-2222-3333-4444-555555555555 principal local administrator look at the checked identity:read scope after the error covers RoleDetailPage
- evidence/settings-page.png route /Settings principal local member look at Work laptop in the open editor after the refused rename covers SettingsPage, CredentialList
- evidence/passkeys-page.png route /Passkeys principal local developer look at the authenticated session and Work laptop retained after Save fails covers PasskeysPage, CredentialList, AuthenticationStateListener
