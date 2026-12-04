# Round 2 — merged findings
**Date:** 2026-12-05
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: tests/foundation/foundation-domain-tests/enumeration-tests.cs:368
- Description: The task Gates require the fast group and the integration group. Round 1 found that record missing. Implement-fix-2 ran both groups. Three tests still expected pre-rename names. The Swatch JSON expectation is now `PrimaryColor` / `AccentColor` with enumeration values `Red` and `Blue`. The OpenAPI assertion reads `authenticatorAttachment`. The form-prefill double's property is `Command` again, with `[TypeStemIdentifier]` and a reason, because `FormPrefill.DetailsType` finds that name by reflection. Those three files were rerun green. The post-fix build and audit are in the gate record.
- Suggestion: none remaining
- Source: general
- Disposition notes: Fixed in implement-fix-2. Re-verified in round 2 against the diff and the gate record. Stays fixed.

## Duplicates / conflicts

- One reviewer. M1 is the round 1 id, carried forward. No new findings.

## Evidence

Each file below was opened and judged as a product page: title against the content, placement, and copy. Several captures are the same bytes; the judgment still names every file. Human labels (Kind, Status, Severity, Trust) stayed words. No page showed a type-stem identifier such as `FeedbackKind` or `AuthenticatorAttachment` as copy. This delta did not change a product UI file.

- `evidence/page.png`, `evidence/home-page.png`, `evidence/time-warp-page.png`, and `evidence/shell-user-card.png` are one capture of `/`. The title TimeWarp.Architecture matches the Welcome, Built with, and Signed in cards. The shell shows the app bar, sidebar groups, breadcrumb Home, footer (Feedback, Site map), and the sidebar Member card (M avatar). Copy is complete sentences. The footer control reads 2.0.0.0. The feedback item records the informational version 2.0.0-beta.36. That split is the existing version property.
- `evidence/profile.png` is `/` with the account menu open: Profile, Settings, Agent links, Feedback, Sign out. The labels match those destinations. Placement is the top-bar avatar.
- `evidence/command-palette.png` is the Ctrl-K palette on `/`. The field title "Search pages and commands" matches the page list (Agent links, AI, Authentication, Chat, Claims, Counter, Design System) and the routes under each row. The hint line is present.
- `evidence/agent-ask.png` is the Ask panel on `/`. The heading Akili and the greeting match the four starters (Find a page, Explain this page, Run an action, Check approvals). The panel sits on the right of the home content.
- `evidence/ask-edit-mode-pill.png` shows the edit-mode menu. "Ask before editing" (checked) and "Automatically edit" match the two modes. The helper "Always allow edits for this conversation" is cut at the right edge of the shot. The option titles are fully visible.
- `evidence/ask-settings-menu.png` shows Agent access active, an expiry, and Configure permissions. The title matches that status. The menu sits above the composer.
- `evidence/ask-reference-picker.png` is titled "Reference a resource" and lists Credentials, Feedback items, My feedback, Principals, and Roles with their prefixes. The title matches the list.
- `evidence/ask-tag-chips.png` is the open chip "Card: Welcome to TimeWarp.Architecture". Text is the welcome sentence. Page is `/`. The title matches the home card.
- `evidence/link-preview-meta.png` is the anonymous document head. The title is TimeWarp.Architecture. The description, `og:*`, and `twitter:*` tags repeat the home-page sentence. `og:url` is the isolated host. Title, description, and tags agree.
- `evidence/ai-page.png` is `/Admin/AI`. The title AI matches Assistant name (Akili), the xAI API key section, and the Ask API key policy. The save button sits at the end of the assistant block. Copy explains that a configured deployment key wins.
- `evidence/admin-feedback.png` and `evidence/feedback-admin-list-page.png` are one capture of `/Admin/Feedback`. The title Feedback review matches the filter and the table (Title, Kind, Status, Severity, Filed, Owner). The filed row is Complaint, New, Unset. "Open (default)" is the empty status filter, so a New row under it is consistent. The filed timestamp is truncated in the cell.
- `evidence/feedback-admin-item-page.png` is the admin item. The title Feedback item matches Kind, Status, Severity, Owner, the markdown body (bold Expected, link "the counter"), and Set severity. Breadcrumb is Home / Feedback review / Feedback item.
- `evidence/feedback-list-page.png` is `/Feedback`. The title Feedback matches File feedback (Kind, Title, Details, attachments). Kind is labeled Kind, and the value is Complaint. Your filings starts below the visible area.
- `evidence/feedback-item-page.png` and `evidence/feedback-body.png` are one capture of the filer's item. The title Feedback matches the filing (Complaint, Status New, the title, bold Expected, the counter link, Send reply). The breadcrumb repeats Feedback for the item. The body is the markdown the caption describes.
- `evidence/admin-principals.png` and `evidence/principals-page.png` are one capture of `/Admin/Principals`. The title Principals matches the search and the table (Principal, Display name, Email, Kind, Trust, Active). The row is Human, Keyed, yes. The intro names the break-glass key `Authentication:BootstrapAdministratorPrincipalIds`.
- `evidence/principal-detail-page.png` is the principal. The title Principal matches Status (Kind Human, Trust Keyed, roles), Profile, and the role checkboxes (Member, Administrator, and Developer checked). The id wraps onto a second line inside the status grid.
- `evidence/admin-roles.png` is `/Admin/Roles`. The title Roles matches the four seeded roles and their permission prefixes. New Role is above the table.
- `evidence/role-detail-page.png` and `evidence/role-edit-form.png` are one capture of the Developer role. The title Developer matches the breadcrumb, the name and description fields, Save and Cancel, and the start of the permissions tree. The visible `admin.*` boxes are unchecked, which matches this role's grants on the list page.
- `evidence/authentication-page.png` is `/Admin/Authentication`. The title Authentication matches the setup checklist, the Microsoft 365 policy, and the accepted-tenant list.
- `evidence/settings-page.png` and `evidence/credential-list.png` are one capture of `/Settings`. The title Settings matches the signed-in line and the Passkeys section (Active, Create a passkey, Add an existing passkey). The row reads Built-in, Chrome on Linux.
- `evidence/passkeys-page.png` is `/Passkeys`. The title Passkeys matches the ceremony demo and Passkeys on this account with the one credential. Register and Sign in are in the demo card. Demos are expanded in the sidebar.
- `evidence/profile-page.png`, `evidence/form-prefill-scope.png`, and `evidence/add-passkey-prompt.png` are one capture of `/Profile`. The title Profile matches the form (display name Member, empty optional email, Language English). The page, the section, and the form section are each titled Profile. No passkey prompt is above the section. The caption says that prompt renders only after an Entra sign-in, and this account used a passkey. Display name and language are filled, which is what the prefill caption claims.
- `evidence/design-system.png` and `evidence/design-system-page.png` are one capture of `/DesignSystem`. The title Design System matches the part list and the All view (Brand, Color Tokens). The Developer group is open. Token names and rgb values sit under each swatch.
- `evidence/design-system-part.png` and `evidence/line-chart.png` are one capture of `/DesignSystem/chart-frame`. The breadcrumb Chart frame matches the Chart frame part. The plot is titled Sample series, with three series, axis labels W1 through W5, and a legend. Day, Week, and Month sit on the frame. The usage sample is cut by the bottom of the shot.
- `evidence/message-bars.png` is `/DesignSystem/notifications`. The title Design System and the breadcrumb Notifications (message bars) match the Success and Warning bars at the top, each with a copy icon and Dismiss, and the Info, Success, Warning, Error, and Throw exception actions below.
