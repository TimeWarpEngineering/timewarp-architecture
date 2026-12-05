# Round 1 — merged findings
**Date:** 2026-12-05
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:255
- Description: The profile xAI status sentence (`KeyStatusLine`, lines 55–71) includes the key suffix and is ordinary text in `.twe-page__body`. It has no `data-agent-secret`. Admin → AI marks the same kind of sentence. The task asks for the xAI key status and suffix. The recorded page_context test never asserts a suffix is absent on `/Profile`.
- Suggestion: Mark the suffix text in both the configured sentence and the needs-replacement tail. Leave "No key stored." readable. Extend the page_context test to store a personal key and assert the suffix is absent from page_context on `/Profile`.
- Source: general
- Disposition notes: Fixed. `ProfilePage.razor` renders the status sentence as markup and wraps the suffix in `<span data-agent-secret>` in both the configured sentence and the needs-replacement tail; "No key stored." stays plain text. The page_context test saves a personal key on /Profile (a test probe accepts it) and asserts the suffix is absent from page_context. page_context caps its summary at 2000 characters and the Profile language list fills that before the xAI section, so the test also runs the real walk over `[data-qa=UserXaiApiKeySettings]` and asserts `Configured, ends in … [redacted] .` with no suffix.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalsPage.razor:121
- Description: The principals grid renders each email as cell text in the page body with no marker. The detail page marks that email. The task says to mark any email the walk reads. The recorded page_context test checks `/Admin/Principals/{id}` and does not open `/Admin/Principals`.
- Suggestion: Wrap the email cell in `<span data-agent-secret>`, matching the detail page. Assert `ada.redaction@example.test` is absent from page_context on `/Admin/Principals`.
- Source: general
- Disposition notes: Fixed. The Email cell in `PrincipalsPage.razor` is `<span data-qa="AdminPrincipalRowEmail" data-agent-secret>`, matching the detail page. The test opens /Admin/Principals, waits for the email in that cell, and asserts it is absent from page_context (the summary reads `Ada Redaction [redacted]`).

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Viewed each file below and judged the page it shows (title against the content, placement, and copy). `integration-card.png` and `ai-page.png` are the same capture (sha256 `94850be3…`). The readme says the component-named files are the route captures copied again. The judgment is of the page, once for each distinct screen.

- `evidence/integration-card.png` — Admin → AI, title **AI**. The breadcrumb is Home / AI and the nav item AI is selected. The body is the assistant name, the xAI API key section, and the start of Ask API key. The title matches that page. The xAI card sits in the xAI API key section, which is the right place. Copy "Ask uses this key. The value is never shown again after you save it." matches the Ask feature (the top bar says Ask Akili, and an Ask API key section follows). The card still shows "Configured, ends in …5821" and the setter id, so a person can read the suffix. That is what a marker is for: the attribute does not mask the screen. The field label repeats "xAI API key" under the section of the same name. It reads as the label of the one field in that section. The green "xAI API key saved." bar is the save confirmation from the test.
- `evidence/ai-page.png` — Same screen as `evidence/integration-card.png`. Same title, placement, and copy.
- `evidence/principal-detail-page.png` — Title **Principal**. The breadcrumb is Home / Principals / Principal, and the body is one principal: status, profile, roles, and the start of approved agent scopes. The title matches a single principal record. The email `ada.redaction@example.test` sits in the Profile list beside Display name, which is the right place, and it is visible. The shell card also shows a truncated copy of that email. That card is the nav chrome, outside `.twe-page__body`, and the walk selector is `.twe-page__body`. The status block shows the principal id. That id is the subject of the page. The detail page marks the email and leaves the display name readable.
- `evidence/credential-list.png` — Title **Settings**. The breadcrumb is Home / Settings, and the body is the signed-in account line plus the Passkeys card. The title matches the settings page. The passkey row sits in the Passkeys card. The fingerprint `a1d6bd05` is visible under "Never used". Its only label is the tooltip `title="Fingerprint"`, which is the existing row, not a change in this diff. "Signed in · TimeWarp account · 65d4de10" is the account display name (`PasskeyAccountName`: the WebAuthn user name for the account). It is a different value from the per-credential fingerprint in the row. Display names stay readable on the principal page. This line is that same kind of name, so it is not a finding.
