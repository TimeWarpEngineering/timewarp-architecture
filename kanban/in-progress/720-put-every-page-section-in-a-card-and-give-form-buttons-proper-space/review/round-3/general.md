# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 56cfe622bb02a453d56cd8ff20aa2492f76a7b7c..5b9d342a6d4ccaebc7614ed5dfdc2a51b3b877d3
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/source/features/ask-tag.ts:366

Violation, fixed in round 2. Ask's Tag could send text the page marks as secret. visibleText now emits [redacted] for text under data-agent-secret, and the Playwright redaction test covers the Chat target card on /Admin/AI and /Profile. This round's delta does not touch it.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:349

Violation, fixed in round 2. Permissions has its own Section, and Permissions and Agent scopes each use FormSection followed by FormActions. That structure and the data-qa values are unchanged by this round's delta, and the Role detail screenshot shows three cards with their own button rows.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/components/composites/Section.razor.css:6

Opportunity, fixed in round 2 in the shared component. Section uses 8px between title and description and 24px after the description, the same as FormSection. The new M7 rule does not match when a description comes first, and profile.png still shows the same spacing in all three cards.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:280

Violation, fixed in round 2. The Profile Section carries its title and description, so the heading shows while loading. A render test holds the fetch and checks the heading.

### M5 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/wwwroot/css/tokens.css:119

Documentation drift, fixed in round 2. The token comment describes --twe-space-6 on each side of the divider and reserves --twe-space-12 for larger blocks.

### M6 — Severity: suggestion — Status: fixed


Opportunity, fixed in round 2. The five editors on the principal, feedback admin and feedback item pages use FormSection and FormActions. work.md lists them and the exceptions for a later build check.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/components/composites/Section.razor.css:10

Opportunity, fixed in the shared component. A Section whose first content is an untitled FormSection no longer adds that part's 24px top margin, so the 16px under the card title applies as in other cards. The selector needs the form part to be the first child of the card body and its body to be the first child of the part, so it does not match titled parts or cards that start with a description or other content. In the feedback admin screenshot the title-to-text distance is about 46px in Activity, Set severity, Reply to filer and Internal note. The role detail and principal screenshots were retaken and agree. work.md adds this distance to the notes for a later browser check.

### M8 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:347

Violation, minor, fixed. Permissions and Agent scopes render only when the role is loaded or GetRole is running, so the loading state is kept and a missing role shows only the 'Role not found.' card. MissingRole_Should_ShowOnlyTheNotFoundCard covers it, and the missing-role screenshot shows one card and the server error message.

## Reviewer notes

Reviewed the delta since round 2 (56cfe622b..5b9d342a6): the new Section.razor.css rule, the RoleDetailPage conditional, the missing-role render test, the refreshed evidence and the updated Results. I checked the CSS rule against every caller of FormSection. It matches only the untitled first parts on the role, principal and feedback admin pages, and leaves Profile, Feedback item, Footer links and the titled parts alone. The RoleDetailPage condition keeps both loading spinners and drops the empty cards for a missing role, and the new test returns a 404 and checks the headings. Callbacks, policies and data-qa values are unchanged. The recorded gates cover the change. I judged the 11 required screenshots and the missing-role one as product pages, and card placement, dividers and button rows follow the rule. The repeated headings on Role detail and Feedback predate this task and are not raised as findings. M1 to M8 are fixed and there are no new findings.
