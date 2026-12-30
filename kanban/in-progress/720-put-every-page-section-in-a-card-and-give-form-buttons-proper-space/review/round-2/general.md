# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0a0e658162e75788313bd383a7870780ddd547a8..56cfe622bb02a453d56cd8ff20aa2492f76a7b7c
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/source/features/ask-tag.ts:366

Violation, fixed. Ask's Tag could send text the page marks as secret. visibleText now emits [redacted] for any text node under data-agent-secret, using the constants exported by page-surface.ts, and the heading label goes through the same function. The Playwright redaction test now picks the Chat target card on /Admin/AI and /Profile with a stored key and checks that the suffix is absent. The Results record that test as passed.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:339

Violation, fixed. Permissions has its own Section. Permissions and Agent scopes each use FormSection followed by FormActions, and the data-qa values are unchanged. The Role detail screenshot shows three cards, each with its own button row.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/components/composites/Section.razor.css:6

Opportunity, fixed in the shared component. Section now puts 8px between title and description and 24px after the description, the same as FormSection. In profile.png all three cards show the same title-to-description distance.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:280

Violation, fixed. The empty HeaderContent is gone, and the Section carries the Profile title and description, so the heading shows during loading. profile-page-prefill-tests.cs checks for the heading and the loading indicator while the fetch is held.

### M5 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/wwwroot/css/tokens.css:119

Documentation drift, fixed. The token comment now says --twe-space-6 is used on each side of the divider and reserves --twe-space-12 for larger blocks.

### M6 — Severity: suggestion — Status: fixed


Opportunity, fixed. The five editors on the principal, feedback admin and feedback item pages now use FormSection and FormActions, with callbacks, policies and data-qa values unchanged. work.md lists them and names compact inline commands as the exception for a later build check.

### M7 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/components/composites/Section.razor.css:6

Opportunity. Cards whose first content is an untitled FormSection start that content 8px lower than the other cards. Trigger (produced): in the /Admin/Feedback/{id} screenshot, title to first text is about 54px in 'Reply to filer' and 'Internal note', and 46px in 'Activity' and 'Set severity'. Before this fix pass the two reply cards held a plain paragraph and matched the others. Cause: the FormSection body has a 24px top margin even when it has no title or description, and this wins over the 16px margin under the Card title. The same applies to Permissions and Agent scopes on Role detail, and to Roles and Principal agent scopes on the principal page. Impact: neighbouring cards on one page do not line up, which is the fault resume item 2 asked to fix on /Admin/AI. By rule 4 the shared component owns this space. Fix: in Section.razor.css add a rule such as '.twe-section ::deep .twe-card__body > .twe-form-section:first-child > .twe-form-section__body:first-child { margin-top: 0; }'. It must not match when a Section description or other content comes first, as on Profile and Feedback item, where the 24px is right. Retake the feedback admin, principal and role detail screenshots. Recurrence: include the title-to-content distance in the browser spacing check that work.md proposes. Found from the screenshots and the CSS; no command was run.

### M8 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:339

Violation, minor. The not-found state of Role detail now shows an extra empty card. Trigger (produced): open a link to a role that was deleted. The first card says 'Role not found.', and below it is a 'Permissions' card with a title and nothing else, because its content renders only when Role is not null. The empty 'Agent scopes' card was already there; the Permissions one is new from the M2 fix. Impact: the task says error states must not change, and an empty card tells the person nothing. Fix: do not render the Permissions and Agent scopes sections when the role is null and GetRole is not running. Keep their loading state. Recurrence: a render test for a missing role that checks only the 'Role not found.' card appears. Found by reading the code; no command was run.

## Reviewer notes

Reviewed the fix delta 0a0e65816..56cfe622b against round 1 findings M1 to M6, the task's card rule and the resume note, and read the shared Section, Card, FormSection and FormActions components it relies on. M1 to M6 are fixed. The secret redaction sits in the shared tag code, so it covers every card. The new action rows keep their callbacks, policies, disabled states and data-qa values. The remaining primary buttons outside FormActions that I checked are commands or inline controls, not separate field editors, except for the feedback severity and status selectors, which work.md names as inline exceptions. A read-only viewer cannot meet an empty role card, because the role validator requires a description. Two new issues come from the fix pass: M7, an 8px title-to-content mismatch in cards that start with an untitled FormSection, and M8, an extra empty Permissions card when the role is not found. Screenshots: titles match their content, buttons sit inside their cards at the right, and no card looks nested. On the feedback admin page the item's own title is drawn larger than the page title. That was there before this task, so it is noted here and not raised as a finding. The recorded gates cover the change.
