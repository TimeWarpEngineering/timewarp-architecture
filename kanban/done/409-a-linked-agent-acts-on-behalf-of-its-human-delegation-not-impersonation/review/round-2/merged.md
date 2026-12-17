# Round 2 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/feedback/download-feedback-attachment/download-feedback-attachment-handler-application.cs:75
- Description: Round 1: a delegated token downloaded feedback files the grant did not allow, and a cross-owner read fell through to the human's roles. Re-checked on the fix delta. The handler reads `CurrentCaller`. A delegated owner needs `feedback.file.self` from `CallerPermissionCheck`; anyone else's filed file needs `admin.feedback.read` or `feedback.read` from the same check. `CallerPermissionCheck` (`caller-permission-check-application.cs:81`) sends a caller with a `DelegationId` to `DelegatedPermissionEvaluator` and does not consult roles. An ordinary agent still resolves through its scopes, and a human session through the session schemes. `Download_Should_HoldALinkedAgentToItsHumansGrant` covers own-file denial under `profile.write`, own-file allow under `feedback.file.self`, and another principal's file under `profile.write`, `feedback.file.self`, `admin.feedback.read`, and `feedback.read`.
- Suggestion: none
- Source: general
- Disposition notes: Fixed in `3213f44d9`. Verified by reading the handler, `CallerPermissionCheck`, and the handler test. No gate re-run.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/identity/authentication-scheme-names-contracts.cs:47
- Description: Round 1: the grant offered human-feature permissions whose contracts stayed on the session schemes, and `GetProfile` never read a delegated bearer. Re-checked on the fix delta. Settings, admin roles and principals, avatar upload/get/delete (contracts and the hand-written `AuthSchemes` copies), attachment upload and remove, and admin reply use `SessionOrAgentToken`. `AgentLinkDelegationReach_Given_` fails when a delegable policy's contract omits the agent scheme, and it skips only the in-app assistant namespace, which the task leaves out. `GetProfile` stays `AllowAnonymous`. `HttpCurrentPrincipalAccessor` authenticates an agent bearer on an anonymous route only when no identity is already present, and it keeps the caller only when the token is delegated. The handler then requires `profile.read` (403, not the demo profile). HTTP tests cover `GetProfile` inside and outside a `profile.read` grant and `GetSiteSettings` inside and outside `settings.read`. Credential, passkey, and link-management contracts were not switched.
- Suggestion: none
- Source: general
- Disposition notes: Fixed in `3213f44d9`. Verified by reading the scheme constant, the switched contracts, the four hand-written endpoints, the accessor, the `GetProfile` handler, and the reach test. No gate re-run.

### M3 — Severity: nit — Status: open
- File: source/container-apps/web/features/profile/delete-profile-avatar/delete-profile-avatar-contracts.cs:8
- Description: Opportunity. Design drift. Trigger: `DeleteProfileAvatar` is authorized with `SessionOrAgentToken` (`delete-profile-avatar-contracts.cs:17`) while its Design region still says "No agent-token scheme: this is the human profile write." Impact: that region is the file's intent record, so a later edit can drop the agent scheme and a delegated `profile.write` grant can no longer delete the human's avatar. The same leftover is `add-feedback-note-contracts.cs:7`, which still says `ReplyToFeedback` stays on the human schemes; `reply-to-feedback-contracts.cs:18` is `SessionOrAgentToken`. Both contracts behave as M2 required.
- Suggestion: Replace those two sentences with the route decision (human sessions and the agent token, policy unchanged). Do not remove the agent scheme. Recurrence: the reach test already pins the attribute; it does not read Design text.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. One reviewer. M1 and M2 are the round-1 ids, re-verified on the fix delta. M3 is new.

## Evidence

Viewed as product pages (title, placement, and copy). The fix pass did not change these pages. The shots are the same files round 1 judged.

- `evidence/admin-feedback-item.png`. The heading "Feedback item" matches the breadcrumb (Home / Feedback review / Feedback item). The filing's title is the content heading, "Filed by my linked agent". "Filed by" sits in the fact list after Owner: "Linked agent {id} for the owner". Activity says "Filer reply by linked agent {id} for the author" and then the reply text. Both name the actor and who they acted for. The id is the same principal id the links page shows for the approved agent. Placement is the metadata row and the activity line. Copy is terse and readable. The timestamps are the same ISO form as the Filed row.
- `evidence/agent-links.png`. The heading "Agent links" matches the breadcrumb (Home / Agent links). The three sections are what linking means, the account id, and optional links. The explainer says the agent never signs in as you, that a grant is everything you can do or chosen permissions with an optional expiry, and that it can never manage credentials or agent links. That matches the model. The approved link shows Status, Can act for you (`feedback.file.self`), and Grant expires (24 Dec 2026, 22:22) inside the link card. The frame ends at Grant expires. Last acted for you, Change grant, and Revoke are the next rows in `AgentLinksPage.razor` (unchanged in this delta). The permission id is the catalog id the editor uses.
- `evidence/feedback-item.png`. The page heading is the item title "Filed by my linked agent", and the section title is "Feedback item". That matches this page's pattern. The breadcrumb is Home / Feedback / the item title. The system attribution is "(by a linked agent)" on "Your reply", inline before the timestamp. It does not name the agent. That matches the filer's copy. There is no filing byline; the admin page is the surface that names the agent. The timestamp format matches the admin page's Filed row.
