# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0a0e658162e75788313bd383a7870780ddd547a8..56cfe622bb02a453d56cd8ff20aa2492f76a7b7c
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 1 | 2 | 0 |
| nit | 1 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/source/features/ask-tag.ts:366

Violation, fixed. Ask's Tag could send text the page marks as secret. visibleText now emits [redacted] for any text node under data-agent-secret, using the constants exported by page-surface.ts, and the heading label goes through the same function. The Playwright redaction test now picks the Chat target card on /Admin/AI and /Profile with a stored key and checks that the suffix is absent. The Results record that test as passed.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:339

Violation, fixed. Permissions has its own Section. Permissions and Agent scopes each use FormSection followed by FormActions, and the data-qa values are unchanged. The Role detail screenshot shows three cards, each with its own button row.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/composites/Section.razor.css:6

Opportunity, fixed in the shared component. Section now puts 8px between title and description and 24px after the description, the same as FormSection. In profile.png all three cards show the same title-to-description distance.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/profiles/pages/ProfilePage.razor:280

Violation, fixed. The empty HeaderContent is gone, and the Section carries the Profile title and description, so the heading shows during loading. profile-page-prefill-tests.cs checks for the heading and the loading indicator while the fetch is held.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/wwwroot/css/tokens.css:119

Documentation drift, fixed. The token comment now says --twe-space-6 is used on each side of the divider and reserves --twe-space-12 for larger blocks.

### M6 — Severity: suggestion — Status: fixed

- Axis: general

Opportunity, fixed. The five editors on the principal, feedback admin and feedback item pages now use FormSection and FormActions, with callbacks, policies and data-qa values unchanged. work.md lists them and names compact inline commands as the exception for a later build check.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/composites/Section.razor.css:6

Opportunity. Cards whose first content is an untitled FormSection start that content 8px lower than the other cards. Trigger (produced): in the /Admin/Feedback/{id} screenshot, title to first text is about 54px in 'Reply to filer' and 'Internal note', and 46px in 'Activity' and 'Set severity'. Before this fix pass the two reply cards held a plain paragraph and matched the others. Cause: the FormSection body has a 24px top margin even when it has no title or description, and this wins over the 16px margin under the Card title. The same applies to Permissions and Agent scopes on Role detail, and to Roles and Principal agent scopes on the principal page. Impact: neighbouring cards on one page do not line up, which is the fault resume item 2 asked to fix on /Admin/AI. By rule 4 the shared component owns this space. Fix: in Section.razor.css add a rule such as '.twe-section ::deep .twe-card__body > .twe-form-section:first-child > .twe-form-section__body:first-child { margin-top: 0; }'. It must not match when a Section description or other content comes first, as on Profile and Feedback item, where the 24px is right. Retake the feedback admin, principal and role detail screenshots. Recurrence: include the title-to-content distance in the browser spacing check that work.md proposes. Found from the screenshots and the CSS; no command was run.

### M8 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/roles/pages/RoleDetailPage.razor:339

Violation, minor. The not-found state of Role detail now shows an extra empty card. Trigger (produced): open a link to a role that was deleted. The first card says 'Role not found.', and below it is a 'Permissions' card with a title and nothing else, because its content renders only when Role is not null. The empty 'Agent scopes' card was already there; the Permissions one is new from the M2 fix. Impact: the task says error states must not change, and an empty card tells the person nothing. Fix: do not render the Permissions and Agent scopes sections when the role is null and GetRole is not running. Keep their loading state. Recurrence: a render test for a missing role that checks only the 'Role not found.' card appears. Found by reading the code; no command was run.

## Evidence

- profile.png
- admin-ai.png
- admin-feedback-01a2c4fa-d6f0-7e87-a51b-0b775b2d9a19.png
- admin-principals-01a2c4f9-f0c1-75f1-b454-ed67d9440904.png
- admin-roles-834b9073-d5ff-40b3-938a-968c23fa76cc.png
- admin-authentication.png
- admin-footerlinks.png
- admin-setup.png
- designsystem-forms.png
- feedback-01a2c4fa-d6f0-7e87-a51b-0b775b2d9a19.png
- todoitems-11111111-1111-1111-1111-111111111111.png
- ask-tag.png

## Reviewer summary

Round 2 review of task 720 at 56cfe622b, covering the fix commit d21c753b4. All six round 1 findings are fixed. The fix pass introduced two small new problems on pages it changed, so I am asking for one more short fix pass.

Open findings:
- M7 (suggestion): on the feedback admin page, the text under "Reply to filer" and "Internal note" sits 8px lower than the text under "Set severity" and "Activity". The same extra 8px now applies to the first content of the other cards that start with an untitled FormSection. This is the kind of mismatch the resume note asked to fix on /Admin/AI. One rule in the shared Section CSS should fix all of them.
- M8 (nit): opening a role that no longer exists now shows an extra empty "Permissions" card. An empty "Agent scopes" card was already there.

I opened all 11 required screenshots and the Ask Tag one. Cards, dividers and button rows follow the rule on every page. The goal restatement still matches the task, so I recorded no misread.

I ran no build, tests, audit or hooks. The implementer's record covers this change: build with 0 warnings, four targeted test files including the Playwright redaction and role page tests, and the audit. No test covers M7 or M8; M7 comes from the screenshots and CSS, and M8 from reading the code.

The branch is 5 commits behind master. I added an interim review disposition to the Results in work.md. The next round needs to replace it with the final one.

## Reviewer detail

fix pass needed for open findings M7, M8
