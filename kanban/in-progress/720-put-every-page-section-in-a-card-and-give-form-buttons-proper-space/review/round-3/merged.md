# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 56cfe622bb02a453d56cd8ff20aa2492f76a7b7c..5b9d342a6d4ccaebc7614ed5dfdc2a51b3b877d3
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/source/features/ask-tag.ts:366

Violation, fixed in round 2. Ask's Tag could send text the page marks as secret. visibleText now emits [redacted] for text under data-agent-secret, and the Playwright redaction test covers the Chat target card on /Admin/AI and /Profile. This round's delta does not touch it.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:349

Violation, fixed in round 2. Permissions has its own Section, and Permissions and Agent scopes each use FormSection followed by FormActions. That structure and the data-qa values are unchanged by this round's delta, and the Role detail screenshot shows three cards with their own button rows.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/composites/Section.razor.css:6

Opportunity, fixed in round 2 in the shared component. Section uses 8px between title and description and 24px after the description, the same as FormSection. The new M7 rule does not match when a description comes first, and profile.png still shows the same spacing in all three cards.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:280

Violation, fixed in round 2. The Profile Section carries its title and description, so the heading shows while loading. A render test holds the fetch and checks the heading.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/wwwroot/css/tokens.css:119

Documentation drift, fixed in round 2. The token comment describes --twe-space-6 on each side of the divider and reserves --twe-space-12 for larger blocks.

### M6 — Severity: suggestion — Status: fixed

- Axis: general

Opportunity, fixed in round 2. The five editors on the principal, feedback admin and feedback item pages use FormSection and FormActions. work.md lists them and the exceptions for a later build check.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/composites/Section.razor.css:10

Opportunity, fixed in the shared component. A Section whose first content is an untitled FormSection no longer adds that part's 24px top margin, so the 16px under the card title applies as in other cards. The selector needs the form part to be the first child of the card body and its body to be the first child of the part, so it does not match titled parts or cards that start with a description or other content. In the feedback admin screenshot the title-to-text distance is about 46px in Activity, Set severity, Reply to filer and Internal note. The role detail and principal screenshots were retaken and agree. work.md adds this distance to the notes for a later browser check.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:347

Violation, minor, fixed. Permissions and Agent scopes render only when the role is loaded or GetRole is running, so the loading state is kept and a missing role shows only the 'Role not found.' card. MissingRole_Should_ShowOnlyTheNotFoundCard covers it, and the missing-role screenshot shows one card and the server error message.

## Evidence

- profile.png
- admin-ai.png
- admin-feedback-01a2c505-d221-750e-b31c-65660b9627e1.png
- admin-principals-01a2c505-9012-77d7-a078-148e22935591.png
- admin-roles-834b9073-d5ff-40b3-938a-968c23fa76cc.png
- admin-authentication.png
- admin-footerlinks.png
- admin-setup.png
- designsystem-forms.png
- feedback-01a2c4fa-d6f0-7e87-a51b-0b775b2d9a19.png
- todoitems-11111111-1111-1111-1111-111111111111.png
- admin-roles-99999999-9999-4999-8999-999999999999.png

## Reviewer summary

Round 3 review of task 720 at 5b9d342a6, covering the fix commit e4dd460ce. Both findings left open by round 2 are fixed, I found nothing new, and the review is clean: all eight findings are fixed.

- M7: cards that start with an untitled form part now line up with the other cards. In the feedback admin screenshot, the title-to-text distance is about 46px in "Activity", "Set severity", "Reply to filer" and "Internal note". The fix is one rule in the shared Section CSS, and it does not affect cards that start with a description, such as Profile.
- M8: a role that does not exist now shows only the "Role not found." card. The Permissions and Agent scopes cards still show their loading state while the role is being fetched. A new render test covers the missing role.

I opened all 11 required screenshots and the missing-role one. Cards, dividers and button rows follow the rule on every page. The goal restatement still matches the task, so I recorded no misread.

I ran no build, tests, audit or hooks. The implementer's record covers this change: build with 0 warnings, the role detail tests including the new one, browser spacing measurements at both widths and themes, and the audit with 0 failures.

Three things are outside the findings:
- Role detail and Feedback still show two headings at the top of their form card ("Administrator" then "Role", "File feedback" then "Feedback"). Both were there before this task.
- The missing-role screenshot is dark, although its evidence line does not say so.
- The branch was 6 commits behind master at the start of this round.

I replaced the interim review disposition in work.md with the final one and left it unstaged for the host.
