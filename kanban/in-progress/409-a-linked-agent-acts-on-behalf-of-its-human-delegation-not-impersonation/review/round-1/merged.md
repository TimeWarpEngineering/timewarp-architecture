# Round 1 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/container-apps/web/features/feedback/download-feedback-attachment/download-feedback-attachment-handler-application.cs:68
- Description: Violation. A live delegated token downloads feedback files the grant does not allow. Trigger: an approved link whose grant is only `profile.write` (or any grant that omits feedback read and `feedback.file.self`). The agent calls `GET api/feedback/attachments/{id}` for a file the human owns, or, when the human holds `admin.feedback.read` or `feedback.read`, for someone else's file. Impact: requirement 4 (effective rights are the human's permissions ∩ the grant − never-delegable, on every request) is skipped. `DownloadFeedbackAttachment` authenticates the agent scheme and has no permission policy (`download-feedback-attachment-contracts.cs:19`). The handler treats `ICurrentPrincipalAccessor`'s subject as the owner (`:68`), so the human's own file is returned with no grant check. For another owner's file, `GetHeldScopesFor` returns null for a delegated caller (`agent-caller-permission-scope-source-server.cs:28`), and `HasCrossOwnerReadAsync` (`:92`) then expands the human's roles through the session scheme (`:103`) instead of `DelegatedPermissionEvaluator`. The endpoint Design still says an agent token is not evaluated under human roles. The recorded HTTP tests prove `UpdateProfile` inside and outside a grant. They never call this route.
- Suggestion: When the caller is delegated, allow the download only if `DelegatedPermissionEvaluator` grants `feedback.file.self` for the subject's own file, or `feedback.read` / `admin.feedback.read` for another owner's file. Keep today's owner and role checks for a non-delegated session, and today's scope check for an ordinary agent token. Recurrence: an HTTP test that a `profile.write`-only delegated token is forbidden for both the subject's attachment and another principal's, and that `feedback.file.self` allows only the subject's.
- Source: general
- Disposition notes:

### M2 — Severity: bug — Status: open
- File: source/container-apps/web/features/identity/authentication-scheme-names-contracts.cs:36
- Description: Violation. A grant lists permissions whose contracts a delegated agent still cannot call. Trigger: the human saves "everything I can do", or ticks `settings.write`, `profile.read`, `admin.roles.manage`, or `feedback.file.self` and then calls the matching contract with the delegated token. Impact: requirement 6 is unmet. The route decision (accept `SessionOrAgentToken`, recorded on `AuthenticationSchemeNames`) is applied only to update profile, submit feedback, get feedback, list my feedback, and reply as filer. These human-feature contracts stay on the session schemes (or, for profile read, anonymous and cookie-only), so the bearer is 401 or, for `GetProfile`, the anonymous mock: `update-site-settings-contracts.cs:26` (`settings.write`), `get-site-settings` (`settings.read`), `update-role-contracts.cs:26` and the other admin role and principal contracts (`admin.*`), `upload-profile-avatar-contracts.cs:20` plus get and delete avatar (`profile.write`), `reply-to-feedback-contracts.cs:18` (`admin.feedback.manage`, while the other triage routes already accept the agent scheme), `upload-feedback-attachment-contracts.cs:19` and remove attachment (`feedback.file.self`), and `get-profile-contracts.cs:30` (`profile.read`; `AllowAnonymous` never runs the agent scheme, and a bearer with no cookie gets the demo profile). The grant editor offers every delegable permission the human holds (`AgentLinksPage.razor:35`), including those. In-app assistant chat stays out of scope (task description). Credential and link-management routes correctly stay off the delegated path. `work.md` notes the profile-read gap and not the others. The recorded tests do not call these routes with a delegated token.
- Suggestion: Switch each of those contracts, and the hand-written `AuthSchemes(...)` copies on the avatar and attachment endpoints, to `SessionOrAgentToken` where the handler already reads `ICurrentPrincipalAccessor`. For `GetProfile`, authenticate a presented agent token before the anonymous mock. Leave credential, passkey, and agent-link management on their current schemes. Recurrence: a test that every delegable id in `PermissionIds.All` has a contract on the agent scheme whose policy is that id, excluding the never-delegable pair.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. One reviewer.

## Evidence

Viewed as product pages (title, placement, and copy), not as a diff.

- `evidence/agent-links.png`. Title "Agent links" matches the breadcrumb and the three sections (what linking means, account id, optional links). The approved link shows Status, Can act for you (`feedback.file.self`), and Grant expires (24 Dec 2026, 22:22) inside the link card, which is the right place. The permission id is the catalog id the editor also uses. The frame ends at Grant expires, so Last acted for you, Change grant, and Revoke are below this shot. Those rows are on the page directly under the expiry row. The new sentences (the agent never signs in as you, the grant, revoke) are plain and match the model. The `GetHumanUx` name in the explainer was already the handoff sentence.
- `evidence/feedback-item.png`. The page heading is the item title "Filed by my linked agent", and the section title is "Feedback item". That matches this page's pattern (the heading is the filing's title). The system attribution is "(by a linked agent)" on "Your reply", inline before the timestamp. It does not name the agent. That matches the filer contract: `ViaLinkedAgent` is set and `ActingAgentPrincipalId` is null on the filer's copy. There is no filing byline. The admin shot is the surface that names the agent. The timestamp format matches the admin page's Filed row.
- `evidence/admin-feedback-item.png`. Chrome title "Feedback item" matches the breadcrumb (Home / Feedback review / Feedback item). The filing's title is the content heading. "Filed by" sits in the fact list after Owner: "Linked agent {id} for the owner". Activity says "Filer reply by linked agent {id} for the author". Both name the actor and who they acted for. The id is the same principal id the links page shows. Placement is the metadata row and the activity line. Copy is terse and readable. ISO timestamps match the Filed row already on this page.
- `evidence/agent-links-grant-editor.png` (opened with the set above; not in the required trio). The top of the page is out of frame. The editor shows "Everything I can do" with the hint that credentials and agent links are never included, a permission list with `feedback.file.self` checked and no credential or link-management ids, Expiry "Keep 24 Dec 2026, 22:22", and Save grant, Remove grant, Cancel, with Revoke under the editor. Title of the editor is not in the crop. The copy matches the grant model.
