# Round 2 — merged findings
**Date:** 2026-12-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

None. Round 1 had no findings to carry.

## Duplicates / conflicts

One reviewer. Nothing to collapse.

## Evidence

Each file was opened and judged as a product page: title against the content, placement, and copy. Paths are under the task folder `evidence/`.

- `evidence/feedback-admin-item-page.png` — Title "Feedback item" matches the open filing. Breadcrumb is Home / Feedback review / Feedback item. The card shows kind Complaint, status New, severity Unset, the body, an empty Activity section, and Set severity with the sentence that the filer does not see severity. Sections stack in that order.
- `evidence/feedback-admin-list-page.png` — Title "Feedback review" matches the filter bar and the one-row grid. The row "Typed id evidence" links onward. Filters sit above the list. The subtitle names title, status, kind, and severity, and those controls are on the page.
- `evidence/role-edit-form.png` — The frame is the edit form. Heading "Role" and "Name and description for this role" match the filled Administrator name and description. Cancel and Save sit at the end of the fields.
- `evidence/role-form.png` — Heading "Role" and "Name and description for the new role" match an empty create form. Name, then description, then Save.
- `evidence/role-detail-page.png` — Heading "Administrator" matches the loaded role. Breadcrumb is Home / Roles / Administrator. Name and description are filled. The intro states that core admin permissions stay, and the admin.* checkboxes under the form are locked. Form actions sit with the name and description; the permission list follows.
- `evidence/roles-list-page.png` — Title "Roles" matches the table (Administrator, Developer, Member, Operator) and the New Role button. Each row has a name link, a description, and permission chips. The intro explains custom roles start empty.
- `evidence/settings-page.png` — Title "Settings" matches the signed-in line and the Passkeys section. One active passkey is listed, Rename is available, and Revoke is disabled with "Add another passkey or agent key before revoking this one."
- `evidence/feedback-item-page.png` — The page heading and the breadcrumb leaf both say "Feedback" (Home / Feedback / Feedback). The open item's own title, "Typed id evidence", is the heading inside the card, with the id, Complaint, Status: New, the body, the permalink, and Send reply. The chrome names the area; the item title is the inner heading. Field order and copy match a filing the person opened.
- `evidence/feedback-list-page.png` — Title "Feedback" matches the file form: kind, title, details, attachments, and the file action at the bottom edge of the frame. The receipt and the filings list sit under the form and are outside this frame. The form that is in frame has the right title, order, and copy.
- `evidence/add-passkey-prompt.png` — The page title stays Settings. The banner title "Add a passkey" matches the Microsoft 365 sentence and the Add a passkey and Later actions. The Passkeys section says there are none yet. The banner sits above the account line and the empty list.
- `evidence/credential-list.png` — One credential row. The label "Passkey" with Active, the created time, "Never used", the fingerprint, Rename, and a disabled Revoke with the last-passkey sentence. Actions sit on the row.
- `evidence/passkeys-page.png` — Title "Passkeys" matches both cards. The first card is labeled a technical ceremony demo and points at the product sign-in. The second card, "Passkeys on this account", shows the same guarded Revoke row. The demo is first and the account list is second, and the copy says which is which.
- `evidence/add-passkey-prompt-nickname.png` — Settings, with "Passkey created." and then "Name this passkey" filled with Passkey, plus Save and Skip. The new passkey is already in the list under that prompt, and Revoke is available on that row.
