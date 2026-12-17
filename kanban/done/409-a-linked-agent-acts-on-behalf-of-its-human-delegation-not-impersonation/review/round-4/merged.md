# Round 4 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/feedback/download-feedback-attachment/download-feedback-attachment-handler-application.cs:75
- Description: Round 1 bug, verified fixed in round 2. This delta does not touch the handler. Status carried forward.
- Suggestion: none
- Source: general
- Disposition notes: Fixed in `3213f44d9`. Re-verified in round 2. Not in the round-4 delta.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/identity/authentication-scheme-names-contracts.cs:47
- Description: Round 1 bug, verified fixed in round 2. This delta does not change schemes. Status carried forward.
- Suggestion: none
- Source: general
- Disposition notes: Fixed in `3213f44d9`. Re-verified in round 2. Not in the round-4 delta.

### M3 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/profile/delete-profile-avatar/delete-profile-avatar-contracts.cs:8
- Description: Round 2 nit, verified fixed in round 3. This delta does not edit those Design regions. Status carried forward.
- Suggestion: none
- Source: general
- Disposition notes: Fixed in `e0e87c28e`. Re-verified in round 3. Not in the round-4 delta.

## Duplicates / conflicts

- None. One reviewer. M1, M2, and M3 keep their ids. No new findings.

## Evidence

Viewed as product pages (title, placement, and copy). The fix pass changed tests only. These shots are the same files earlier rounds judged. The page markup still matches what is on screen.

- `evidence/admin-feedback-item.png`. The page title "Feedback item" matches the breadcrumb (Home / Feedback review / Feedback item). The filing's title is the content heading, "Filed by my linked agent". "Filed by" sits in the fact list after Owner: "Linked agent 01a28499-7712-7d5b-ae0b-93c069da99f0 for the owner". Activity says "Filer reply by linked agent 01a28499-7712-7d5b-ae0b-93c069da99f0 for the author" and then the reply text. Both name the actor and who they acted for. The id is the same principal id the links page shows for the approved agent. Placement is the metadata row and the activity line. Copy is terse and readable. The timestamps use the same ISO form as the Filed row.
- `evidence/agent-links.png`. The heading "Agent links" matches the breadcrumb (Home / Agent links). The three sections are what linking means, the account id, and optional links. The explainer says the agent never signs in as you, that a grant is everything you can do or chosen permissions with an optional expiry, and that it can never manage credentials or agent links. That matches the model. The approved link shows Status, Can act for you (`feedback.file.self`), and Grant expires (24 Dec 2026, 22:22) inside the link card. The frame ends at Grant expires. Last acted for you, Change grant, and Revoke are the next rows on `AgentLinksPage.razor` and sit outside this crop. The permission id is the catalog id the editor uses.
- `evidence/feedback-item.png`. The page heading is the item title "Filed by my linked agent", and the section title is "Feedback item". That matches this page's pattern. The breadcrumb is Home / Feedback / the item title. The system attribution is "(by a linked agent)" on "Your reply", inline before the timestamp. It does not name the agent. That matches the filer's copy (`FeedbackItemPage.razor`). There is no filing byline; the admin page is the surface that names the agent. The timestamp format matches the admin page's Filed row.
