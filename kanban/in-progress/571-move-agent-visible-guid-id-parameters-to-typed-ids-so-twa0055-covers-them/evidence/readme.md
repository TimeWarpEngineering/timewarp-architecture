# Task 571 evidence

Captured 2026-12-06 with Playwright (Chromium, 1280 wide, light) against the in-process Web.Server
over its own Postgres test database (PostgresWebHost), signed in with a virtual passkey. No Aspire
AppHost was started. The first account is Administrator (shown as "Member"); Developer was granted
for /Passkeys.

- evidence/settings-page.png route /Settings principal Administrator (first passkey account) look at the Passkeys section listing the new passkey with Rename and Revoke (CredentialId actions)
- evidence/credential-list.png route /Settings principal Administrator (first passkey account) look at the CredentialList row: nickname, Active badge, fingerprint, Rename and Revoke buttons
- evidence/add-passkey-prompt.png route /Settings principal Administrator with a seeded Entra credential and the passkey revoked look at the "Add a passkey" soft prompt with Add a passkey and Later
- evidence/add-passkey-prompt-nickname.png route /Settings principal Administrator after the prompt's add-passkey ceremony look at the "Name this passkey" form that saves through RenameCredential(CredentialId)
- evidence/passkeys-page.png route /Passkeys principal Administrator plus Developer look at the "Passkeys on this account" CredentialList with Rename and the last-passkey Revoke guard
- evidence/feedback-list-page.png route /Feedback principal Administrator (filer) look at the filed item's receipt id and permalink after submit
- evidence/feedback-item-page.png route /Feedback/01a24c02-59e6-7ef4-a4de-312e1d330c5c principal Administrator (filer) look at the item loaded by OpenFeedback(FeedbackItemId): id, kind, status, title, body, permalink, reply box
- evidence/feedback-admin-list-page.png route /Admin/Feedback principal Administrator look at the admin grid row for the filed item linking to its detail page
- evidence/feedback-admin-item-page.png route /Admin/Feedback/01a24c02-59e6-7ef4-a4de-312e1d330c5c principal Administrator look at the admin item loaded by FeedbackItemId: fields, Activity, Set severity
- evidence/roles-list-page.png route /Admin/Roles principal Administrator look at the role rows (RoleDto.RoleId) and the New Role button
- evidence/role-form.png route /Admin/Roles/New principal Administrator look at the create form (Name, Description, Save)
- evidence/role-detail-page.png route /Admin/Roles/{RoleIds.Administrator} principal Administrator look at the Administrator role loaded by RoleId with locked admin permissions
- evidence/role-edit-form.png route /Admin/Roles/{RoleIds.Administrator} principal Administrator look at RoleEditForm bound to the stored role (Name Administrator, Cancel, Save)
