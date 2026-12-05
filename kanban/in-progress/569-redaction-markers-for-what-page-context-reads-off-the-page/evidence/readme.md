# Evidence

Captured by `page-context-redaction-playwright-tests.cs` (in-process Web.Server, Chromium, virtual
passkey, first account is Administrator). The markers add attributes only, so each page renders as
before; page_context for the same page (printed by the test) reads the marked value as `[redacted]`.

- evidence/settings.png route /Settings principal first passkey account (Administrator) look at the passkey row: the fingerprint still shows on screen
- evidence/admin-ai.png route /Admin/AI principal first passkey account (Administrator) look at the xAI card meta line ("ends in …5821", setter id) still shown on screen
- evidence/admin-principals-id.png route /Admin/Principals/{id} principal first passkey account (Administrator) look at the Profile section Email row still shown on screen
