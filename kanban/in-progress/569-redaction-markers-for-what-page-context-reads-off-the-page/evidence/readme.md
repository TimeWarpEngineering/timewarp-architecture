# Evidence

Captured by `page-context-redaction-playwright-tests.cs` (in-process Web.Server, Chromium, virtual
passkey, first account is Administrator). The markers add attributes only, so each page renders as
before; page_context for the same page (printed by the test) reads the marked value as `[redacted]`.

- evidence/settings.png route /Settings principal first passkey account (Administrator) look at the passkey row: the fingerprint still shows on screen
- evidence/admin-ai.png route /Admin/AI principal first passkey account (Administrator) look at the xAI card meta line ("ends in …5821", setter id) still shown on screen
- evidence/admin-principals-id.png route /Admin/Principals/{id} principal first passkey account (Administrator) look at the Profile section Email row still shown on screen
- evidence/profile.png route /Profile principal first passkey account (Administrator) look at the xAI API key status "Configured, ends in …7342." still shown on screen (review round 1, M1)
- evidence/admin-principals.png route /Admin/Principals principal first passkey account (Administrator) look at the grid Email cell (ada.redaction@example.test) still shown on screen (review round 1, M2)

Per touched component (same captures, named for the component the gate maps from the diff):

- evidence/integration-card.png route /Admin/AI principal first passkey account (Administrator) look at the xAI IntegrationCard meta line (MetaSecret: "ends in …5821", setter id) rendered unchanged
- evidence/ai-page.png route /Admin/AI principal first passkey account (Administrator) look at the AiPage xAI API key section with the saved key's status card
- evidence/principal-detail-page.png route /Admin/Principals/{id} principal first passkey account (Administrator) look at the PrincipalDetailPage Profile section Email row rendered unchanged
- evidence/credential-list.png route /Settings principal first passkey account (Administrator) look at the CredentialList passkey row and its fingerprint rendered unchanged
- evidence/profile-page.png route /Profile principal first passkey account (Administrator) look at the ProfilePage xAI API key status sentence, suffix rendered unchanged
- evidence/principals-page.png route /Admin/Principals principal first passkey account (Administrator) look at the PrincipalsPage grid Email column rendered unchanged
