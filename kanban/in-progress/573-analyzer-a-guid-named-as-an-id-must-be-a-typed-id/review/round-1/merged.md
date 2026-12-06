# Round 1 — merged findings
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
- File: skills/tw-web-api-contracts/SKILL.md:433
- Description: The validation checklist still lists `{Id:guid}` as a correct `[ApiRoute]` constraint, and the attribute table at line 86 leads with `{Id:guid}` → `Guid Id`. TWA0056 reports that segment. `references/typed-ids.md` and the later paragraph in `references/route-grammar.md` say to write `{AgentHumanLinkId:AgentHumanLinkId}`, but `route-grammar.md:22` still calls `api/items/{ItemId:guid}` valid with the caveat thirty lines below. An agent following the checklist writes a route the new rule rejects.
- Suggestion: Make the checklist and the attribute-table example a typed-id segment, and move the "valid" grammar example off an id-named `:guid` token (or say on that line that TWA0056 rejects it).
- Source: general
- Disposition notes: fixed in implement-fix-2. The SKILL.md attribute table now shows `{RoleId:RoleId}` and `{Date:datetime}` and says `guid` is for a value that is not an id (TWA0056); the checklist says `{RoleId:RoleId}` for an id, never `{…Id:guid}`. `route-grammar.md` line 22 uses `{ItemId:ItemId}` and the kept-token example is `{Count:int}`.

### M2 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackItemPage.razor:51
- Description: On the filer permalink, the page title, the breadcrumb, and the section title are all "Feedback". The card then shows an unlabeled Guid (`01a24ca0-ae7d-74d7-9794-65f1c6040053`), a bare "Complaint", and "Status: New" before the item title "Picker and paste". The permalink's link text is the raw path. The same capture is `evidence/feedback-item-page.png` and `evidence/feedback-body.png`. The admin item page in this set labels Kind, Status, Severity, and Owner and puts the item title in the heading.
- Suggestion: When the item is loaded, use its title as the page heading, label the receipt id and the kind, and give the permalink a word of link text instead of the raw route.
- Source: general
- Disposition notes: fixed in implement-fix-2. The page heading and breadcrumb are the item title once it loads ("Feedback item" before), the section is "Feedback item", Receipt, Kind, Status and Link are labeled in a definition list, and the permalink reads "Permalink". New capture: evidence/feedback-item-page.png.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

Each file below was opened and judged as a product page: title against the content, placement, and copy.

- `evidence/web-mcp-agent-surface.png` — Signed-out Home. The heading "TimeWarp.Architecture" and the "Home" breadcrumb match the welcome copy and the sign-in card. No pending WebMCP approval is on screen (that region renders only while a call is waiting), and the header is not a signed-in principal. The page itself is coherent.
- `evidence/feedback-body.png` — Same capture as `evidence/feedback-item-page.png`. Judged with M2.
- `evidence/feedback-owner-link.png` — Heading "Feedback review" matches the list and the filter subtitle. The Owner column shows "Member" as a link; "Owner name" is the item title in the Title column. The Filed timestamp is clipped (`2026-12-06T18:3…`) by the grid column. The owner link is in the right column.
- `evidence/feedback-admin-item-page.png` — Heading "Feedback item" matches the breadcrumb. "Dark theme broken" is the in-card title. Kind, Status, Severity, Filed, Page, and Owner are labeled, and the owner "Member" is a link. Attachments read "file no longer stored", which is clear missing-file copy.
- `evidence/principal-detail-page.png` — Heading "Principal" is the resource type; "Ada Redaction" is in the profile and the header. The id is labeled "Principal" and wraps in the status row. Roles and Save are in place. The record loaded.
- `evidence/role-detail-page.png` — Heading "Administrator" matches the breadcrumb, the name field, and the description. The permission tree sits under the form. The help text is dense and includes the status code 409. The title matches the role.
- `evidence/authentication-page.png` — Heading "Authentication" matches the breadcrumb, the setup checklist, the tenant list, and the passkey policy. Tenant ids are labeled. The copy says why Microsoft 365 sign-in is offered.
- `evidence/agent-links-page.png` — Heading "Agent links" matches the three cards. The account id is labeled. The button reads "Copied", the success state after copy (the resting label is "Copy"). "No agent links yet." is a clear empty state.
- `evidence/agent-ask.png` — The panel title "Akili" and "New conversation" match the empty greeting and the four starters. The composer placeholder and "Chats are recorded" are clear. No raw id is shown, which fits an id that stays in the browser.
- `evidence/feedback-item-page.png` — Same capture as `evidence/feedback-body.png`. Heading, breadcrumb, and section all say "Feedback" while the item title "Picker and paste" sits under an unlabeled Guid and a bare "Complaint". See M2.
- `evidence/feedback-list-page.png` — Heading "Feedback" matches the filing form. "File feedback" and the intro match the fields. The details box shows the markdown the composer inserted for `notes.txt`, and the attachment row shows the file name and Remove. That is the editor plus the file chip.
