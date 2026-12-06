# Round 2 — merged findings
**Date:** 2026-12-07
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: skills/tw-web-api-contracts/SKILL.md:86
- Description: The attribute table, the validation checklist, and the route-grammar examples no longer present an id-named `{…Id:guid}` segment as something to write. `{CredentialId:guid}` remains only as the constraint the generator emits, with the next sentence saying TWA0056 reports a handwritten `{…Id:guid}`.
- Suggestion: none remaining
- Source: general
- Disposition notes: confirmed fixed on the round-2 delta (`61bbc242b`). No regression in the skill pages that state the rule.

### M2 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackItemPage.razor:42
- Description: The filer permalink heading and breadcrumb are the item title. Receipt, Kind, Status, and Link are labeled, and the link text is "Permalink".
- Suggestion: none remaining
- Source: general
- Disposition notes: confirmed fixed on `evidence/feedback-item-page.png` (same capture as `evidence/feedback-body.png`). The reply box is empty because no reply has been sent.

## Duplicates / conflicts

- One reviewer. M1 and M2 are the round-1 ids, carried forward as fixed. No new findings.

## Evidence

Each file below was opened and judged as a product page: title against the content, placement, and copy.

- `evidence/web-mcp-agent-surface.png` — Signed-out Home. The heading "TimeWarp.Architecture" and the "Home" breadcrumb match the welcome copy, the stack list, and the sign-in card. No pending WebMCP approval is on screen. The page is coherent.
- `evidence/feedback-body.png` — Same capture as `evidence/feedback-item-page.png`. Judged with that file.
- `evidence/feedback-owner-link.png` — Heading "Feedback review" matches the filter subtitle and the list. The Owner column shows "Member" as a link. "Owner name" is the item title in the Title column. The Filed value is clipped (`2026-12-06T18:3…`). The owner link sits in the Owner column.
- `evidence/feedback-admin-item-page.png` — Heading "Feedback item" matches the breadcrumb. "Dark theme broken" is the in-card title, and the body sentence matches it. Kind, Status, Severity, Filed, Page, and Owner are labeled. The owner "Member" is a link. Both attachments read "file no longer stored".
- `evidence/principal-detail-page.png` — Heading "Principal" is the resource type. "Ada Redaction" is the display name and the header account. The id is labeled "Principal" and wraps in the status row. Roles and Save are in place. The record loaded.
- `evidence/role-detail-page.png` — Heading "Administrator" matches the breadcrumb, the name field, and the description. The permission tree sits under the form. The help text is dense and includes the status code 409. The title matches the role.
- `evidence/authentication-page.png` — Heading "Authentication" matches the breadcrumb, the setup checklist, the tenant list, and the passkey policy. Tenant ids are labeled. The checklist copy says why Microsoft 365 sign-in is offered.
- `evidence/agent-links-page.png` — Heading "Agent links" matches the three cards. The account id is shown beside "Copied", the success state after copy. "No agent links yet." is a clear empty state. The middle card's help is dense and sits under the id it explains.
- `evidence/agent-ask.png` — The panel title "Akili" and "New conversation" match the empty greeting and the four starters. The composer placeholder and "Chats are recorded" are clear. No raw id is shown.
- `evidence/feedback-item-page.png` — Heading and current breadcrumb are "Picker and paste", the filed title. The card section is "Feedback item". Receipt, Kind (Complaint), Status (New), and Link are labeled, and the link text is "Permalink". `notes.txt` is the attachment. The reply box under it is empty.
- `evidence/feedback-list-page.png` — Heading "Feedback" matches the filing form. Kind is Complaint, the title field is "Picker and paste", the details box shows the markdown inserted for `notes.txt`, and the attachment row shows that file name and Remove.
