# Round 2 — merged findings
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
- File: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:253
- Description: The profile xAI status sentence included the key suffix as ordinary text in `.twe-page__body`. Round 1.
- Suggestion: Mark the suffix in the configured sentence and the needs-replacement tail.
- Source: general
- Disposition notes: Still fixed on re-review. The configured sentence and the needs-replacement tail each wrap the suffix in `<span data-agent-secret>`. "No key stored." is plain text. The test saves a personal key (`AcceptingXaiApiKeyProbe` is registered only on the test host), waits until `…7342` is on screen, asserts page_context on `/Profile` does not contain that suffix, and asserts the real walk over `[data-qa=UserXaiApiKeySettings]` contains `Configured, ends in … [redacted] .`. `readText` inserts spaces around a secret descendant, which is the string the assertion matches. The viewport capture shows the sentence as `Configured, ends in …7342.`

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/admin/principals/pages/PrincipalsPage.razor:121
- Description: The principals grid rendered each email as cell text with no marker. Round 1.
- Suggestion: Wrap the email cell in `<span data-agent-secret>` and assert the address is absent from page_context on `/Admin/Principals`.
- Source: general
- Disposition notes: Still fixed on re-review. The Email cell is `<span data-qa="AdminPrincipalRowEmail" data-agent-secret>`. The test waits for `ada.redaction@example.test` in that cell, then asserts page_context on `/Admin/Principals` does not contain the address and does contain `[redacted]`. The capture shows the address in the Email column.

## Duplicates / conflicts

- One reviewer. Nothing to collapse. No new findings on the fix delta.

## Evidence

Viewed each file below and judged the page it shows (title against the content, placement, and copy). Each capture is 1280×900. Pairs that share a sha256 are the same capture copied under the component name.

- `evidence/integration-card.png` — Admin → AI, title **AI**. Breadcrumb Home / AI, and the nav item AI is selected. The body is the assistant name, the xAI API key section, and the start of Ask API key. The title matches that page. The xAI card sits in the xAI API key section. Copy "Ask uses this key. The value is never shown again after you save it." matches the Ask feature (the top bar says Ask Akili, and an Ask API key section follows). The card shows "Configured, ends in …5821" and the setter id, so a person can read the suffix. The field label repeats "xAI API key" under the section of the same name, as the label of the one field in that section. The green "xAI API key saved." bar is the save confirmation. sha256 `94850be3…`, same file as `evidence/ai-page.png`.
- `evidence/ai-page.png` — Same screen as `evidence/integration-card.png`. Same title, placement, and copy.
- `evidence/principal-detail-page.png` — Title **Principal**. Breadcrumb Home / Principals / Principal. The body is one principal: status, profile, roles, and the start of approved agent scopes. The title matches a single principal record. The email `ada.redaction@example.test` sits in the Profile list beside Display name, and it is visible. The shell card shows a truncated copy of that email in the nav chrome. The status block shows the principal id, which is the subject of the page. sha256 `c31e5f97…`.
- `evidence/principals-page.png` — Title **Principals**. Breadcrumb Home / Principals, and the nav item Principals is selected. The body is the operator note, a "Search by name or email" field, and a grid titled Principals with columns Principal, Display name, Email, Kind, Trust, and Active. The title matches the list. The one row shows Ada Redaction, and the email sits in the Email column (the column clips it to `ada.redaction@exa…`). Kind, Trust, and Active read Human, Keyed, and yes. The shell card again shows the truncated email in the nav chrome. sha256 `33744f55…`.
- `evidence/credential-list.png` — Title **Settings**. Breadcrumb Home / Settings. The body is the signed-in account line and the Passkeys card. The title matches the settings page. The passkey row sits in the Passkeys card: Active, Built-in · Chrome on Linux, a created time, Never used, and the fingerprint `a1d6bd05` under that line. Rename and Revoke sit on the row. Revoke is inactive, with the sentence "Add another passkey or agent key before revoking this one." "Signed in · TimeWarp account · 65d4de10" is the account line above the card. sha256 `61fd07e3…`.
- `evidence/profile-page.png` — The content pane is scrolled, so this 1280×900 frame starts at **Preferences** (language, region, theme, notifications, Cancel, Save) and continues into **xAI API key**. The page heading Profile is above the frame. The sections in the frame match their headings. The status sentence under "Ask can bill this key to your xAI account. The value is never shown again after you save it." reads `Configured, ends in …7342.` with the suffix visible and no extra gap around it. The field under that sentence is empty ("Paste a key"), labeled xAI API key, with Save key and Clear key. The shell shows Ada Redaction and a truncated email in the nav chrome. sha256 `b031115e…`.
