## Goal (implementer restatement)

Put every page section in a card and give form buttons proper space
### The rule

1. Every section of a page sits in a card (`Section`, or `Card` where a page needs no loading state or policy).
2. A divider is used only inside a card, between the parts of the same form (`FormSection`). The last part of a form draws no line of its own under its fields unless buttons follow it.
3. A form's buttons (`FormActions`) are inside that form's card, after the fields they save.
4. The shared components own the space around dividers and buttons. A page adds none itself.

### Propagation

required

### Requirements

### Shared components

- Fix the button spacing in `FormSection` / `FormActions`, not in a page. Today `FormSection:last-of-type` removes the bottom margin, `FormActions` has no margin, and the section's bottom padding is above the line, so nothing separates the line from the buttons. Card 234 review round 1 (M2 and M3) explains how it got that way. The line above the buttons stays; the missing space is the fault.
- `FormContainer` keeps its present spacing. Check that the fix does not add a second gap there.
- Correct the Design regions of the components that describe the old spacing.

### Pages that break the rule

Paths are under `source/container-apps/web/projects/web-spa/features/`.

| Page | Today |
|---|---|
| `/Admin/AI` (`admin/ai/pages/AiPage.razor`) | dividers, no cards |
| `/Admin/Authentication` (`admin/site-settings/pages/AuthenticationPage.razor`) | dividers, no cards |
| `/Admin/FooterLinks` (`admin/site-settings/pages/FooterLinksPage.razor`) | no card, only lines between rows |
| `/Profile` (`profiles/pages/ProfilePage.razor`) | cards, except "Chat target" |

- On `/Admin/AI`, "Answer scope" puts its buttons inside its `FormSection`, unlike the rest of the page. Make it the same as the others.
- A bordered row such as "Chat API … Configured" may stay inside a card if it still reads well. Avoid a card that looks like a second card around it.
- `/Admin/Setup` draws its cards with its own CSS. Use the shared `Card` unless a reason against it is found, and record that reason in its Design region.
- Check the pages that already have dividers inside a card for the same button fault: New role, Role detail, Profile and the form on `/Feedback`.
- Go through the remaining pages once against the rule. Fix a small break; list anything larger in `work.md`.

### What must not change

- What the pages do: fields, validation, saving, permissions, loading and error states, and the `data-qa` attributes the tests use.

### Written down

- State the rule once, in the `tw-blazor` skill of this repository, beside its text on `Section` and the form components. The Purpose and Design regions of `Section`, `Card`, `FormSection` and `FormActions` say when to use each one and agree with it.
- The Forms sample on `/DesignSystem` shows the rule: a card with two form parts, a divider and the buttons.

### Out of scope

- A build check that enforces the rule. Steven wants the pages fixed first and will decide on enforcement afterwards. In `work.md`, note what a check could test and which pages would need an exception.

### Checklist

- Button spacing fixed in the shared form components
- AI, Authentication, Footer links and Profile follow the rule
- Setup uses the shared card, or its Design region says why not
- New role, Role detail and Feedback checked for the button fault
- Remaining pages checked against the rule
- Rule written in the `tw-blazor` skill, component regions agree
- Forms sample shows the rule
- Screenshots of every changed page, light and dark, and at 390 pixels wide, looked at for button spacing and cards inside cards
- Notes for a later build check in `work.md`

### Resume note

The work is good and the button spacing is right. Resume from the pushed branch; do not start over.
Fix the evidence line that parked the walk, and four small things seen in the screenshots.

1. Evidence gate: the readme line of `designsystem-forms.png` ends with `covers FormsSample, DesignSystemPage, DesignSystemParts`. The gate ignores the whole clause when it names a file that is not one of the changed UI files. End the line with `covers FormsSample` only. Check the other covers clauses for the same mistake.
2. `/Admin/AI`, "Answer scope": the description sits lower under the title than in the other cards of the page. Make the distance the same.
3. `/Profile`: the first card is titled "Profile", then shows "Profile picture", then "Profile" again. The picture has its own buttons and is not part of the form that Save saves, so by the card rule it is a section of its own. Give it its own card, titled "Profile picture", and let the form's card start with its "Profile" part, without the repeated title. Keep the `data-qa` attributes and the loading state.
4. Forms sample on `/DesignSystem/forms`: the introduction touches the "Profile" heading under it; add the normal space between them. Its text still names `--twe-space-12` for the gap between form parts, but the component now uses `--twe-space-6` on each side of the divider. Say what the component does.
5. New role, Role detail and the form on `/Feedback` changed their look through the shared component but have no screenshot. Add one light desktop screenshot of each.

Take new screenshots of the pages changed by 2, 3 and 4, look at them, run the tests of those
pages again, and commit.

### Round 2 findings

- M7. Align the title-to-content distance when an untitled FormSection comes first. Retake the feedback admin, principal and role detail screenshots.
- M8. Do not render the Permissions and Agent scopes sections when the role is null and GetRole is not running. Keep their loading state. Add a missing role render test.

## Session

- Round 1 fix pass, 2026-12-30. Preserve secret redaction in Ask tags, separate role permissions, align Profile headings through loading, correct spacing documentation and check principal and feedback actions.

2026-12-30 · Task 720 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T02:59:28Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T03:00:16Z
- Evidence gate: parked at the evidence gate: 1 of 15 changed UI files are not covered yet: missing source/container-apps/web/projects/web-spa/features/design-system/samples/FormsSample.razor (evidence/forms-sample.png)

- Resumed on 2026-12-30 from the pushed branch. Corrected the FormsSample coverage clause and checked all other names against the changed UI files.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T03:13:36Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8df30087-4fb1-40d3-9d4c-c8104aa38cf7, max-turns 200, artifacts verdict.json — 2026-12-30T03:17:06Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T03:28:21Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-30T03:40:06Z

### Page inventory and later build check

I checked the routed TimeWarpPage views and followed the form components into their callers. New Role and Role detail use RoleForm and RoleEditForm. Both put FormActions immediately after FormSection in a card, as does Feedback. The shared selector covers those three and Profile. Todo Item had an extra Card around TodoItemFormContainer, which already uses the card in FormContainer. Removing the outer card leaves the container's 24px column gap intact. Setup now uses Card for the guide and checklist. The initial inventory missed independent actions inside those cards. Round 1 corrections follow.

- M1. Ask Tag now applies the page surface secret marker to visible text and heading labels. The browser test picks Chat target on both Admin AI and Profile with a saved key.
- M2. Role detail now gives Permissions a section separate from RoleEditForm. Permissions and Agent scopes each use FormSection and FormActions.
- M3–M5. Section aligns descriptions with FormSection. Profile uses its Section title during loading and after the fetch. The held-fetch render test checks the heading and loading indicator. The token comment now describes both sides of the divider.
- M6. PrincipalDetailPage uses action rows for Roles and Principal agent scopes. FeedbackAdminItemPage uses them for Reply to filer and Internal note. FeedbackItemPage uses one for Reply. All five keep their original callbacks and authorization boundaries.

A future Razor check could follow child fragments through EditForm, FormPrefillScope, authorization and conditionals. Flag section content outside Card or Section, nested cards, FormActions inside a FormSection, and a submit or save button outside FormActions or its form's card. Include the role trees, both principal editors and all three feedback text areas as positive cases. They need no exception. Distinguish compact inline commands such as Feedback admin's status selector from a separate reply editor. Test the computed divider and gap in a browser. Compare the title-to-content distance for plain content and an untitled first FormSection. Check the separate description margins when a description comes first. Allow FormContainer's main wrapper and column gap (Todo Item), the catalog and usage panel on Design System, page introductions such as New Role, and inline controls such as Profile picture, Setup checklist items and Footer links row commands. The AI status banner is an IntegrationCard, not another section. A tag-only scan would miss the dynamic Design System samples and misreport Todo Item.

## Results

AI, Authentication, Footer links, Profile and Setup now use shared cards. FormSection draws a divider only before another form part or its actions, with 24px on each side. Each Answer scope editor keeps its own save row. Todo Item uses the single card already provided by FormContainer. Profile picture has its own loading card and Profile retains its heading during loading. Role permissions have a separate card. Untitled forms start at the same distance below a card title as plain content. A missing role leaves only the Role card. Role, principal and feedback editors use shared action rows. Ask redacts secret text when someone tags a card. Answer scope uses the same title spacing as the other AI cards. The Blazor skill, component guidance and two-part Forms sample show the same rule.

### How to validate

Smoke — Run `Postgres__UseDataVolume=false DcpPublisher__RandomizePorts=true ./bin/dev run`. Register the first administrator with a passkey. Give this test account the Developer role for Design System and Todo Item. Open the routes below at 1360px and 390px in both themes. Check New Role, an editable Role detail and Feedback too.

Expect — Each section has one card. A divider separates adjacent parts and precedes the buttons with 24px of space on each side. A final group without actions has no trailing divider. The buttons stay inside their card when wrapping. Todo Item retains one 24px gap without a divider.

Playwright CLI used a virtual passkey and an ephemeral PostgreSQL database. I added Developer to that local account in the test database. I inspected all 28 captures and checked card nesting and action bounds in the DOM. No nested shared card or overflowing action row appeared. New Role, Administrator Role detail and Feedback each measured 24px below a 1px divider at both widths. Todo Item measured 24px with no border.

On resume, check that Profile picture and Profile have separate cards and that only one heading names each. I inspected the 12 refreshed light, dark, desktop and 390px captures and three new light desktop captures below. Playwright measured 8px between every AI title and description, 24px from the Forms introduction to Profile and 24px after each action divider. No nested cards or right-edge overflows appeared. The temporary Chromium session accepted the local development certificate.

#### Evidence

- `/Admin/AI` [light](evidence/admin-ai.png), [dark](evidence/admin-ai-dark.png), [light 390px](evidence/admin-ai-390.png), [dark 390px](evidence/admin-ai-dark-390.png)
- `/Admin/Authentication` [light](evidence/admin-authentication.png), [dark](evidence/admin-authentication-dark.png), [light 390px](evidence/admin-authentication-390.png), [dark 390px](evidence/admin-authentication-dark-390.png)
- `/Admin/FooterLinks` [light](evidence/admin-footerlinks.png), [dark](evidence/admin-footerlinks-dark.png), [light 390px](evidence/admin-footerlinks-390.png), [dark 390px](evidence/admin-footerlinks-dark-390.png)
- `/Admin/Setup` [light](evidence/admin-setup.png), [dark](evidence/admin-setup-dark.png), [light 390px](evidence/admin-setup-390.png), [dark 390px](evidence/admin-setup-dark-390.png)
- `/DesignSystem/forms` [light](evidence/designsystem-forms.png), [dark](evidence/designsystem-forms-dark.png), [light 390px](evidence/designsystem-forms-390.png), [dark 390px](evidence/designsystem-forms-dark-390.png)
- `/todoitems/11111111-1111-1111-1111-111111111111` [light](evidence/todoitems-11111111-1111-1111-1111-111111111111.png), [dark](evidence/todoitems-11111111-1111-1111-1111-111111111111-dark.png), [light 390px](evidence/todoitems-11111111-1111-1111-1111-111111111111-390.png), [dark 390px](evidence/todoitems-11111111-1111-1111-1111-111111111111-dark-390.png)
- `/Admin/Roles/New` [light desktop](evidence/admin-roles-new.png)
- `/Feedback` [light desktop](evidence/feedback.png)

- `/Profile` [light desktop](evidence/profile.png) · [dark desktop](evidence/profile-dark.png) · [light 390px](evidence/profile-390.png) · [dark 390px](evidence/profile-dark-390.png)
- `/Admin/Roles/834b9073-d5ff-40b3-938a-968c23fa76cc` [light desktop](evidence/admin-roles-834b9073-d5ff-40b3-938a-968c23fa76cc.png) · [dark desktop](evidence/admin-roles-834b9073-d5ff-40b3-938a-968c23fa76cc-dark.png) · [light 390px](evidence/admin-roles-834b9073-d5ff-40b3-938a-968c23fa76cc-390.png) · [dark 390px](evidence/admin-roles-834b9073-d5ff-40b3-938a-968c23fa76cc-dark-390.png)
- `/Admin/Principals/01a2c505-9012-77d7-a078-148e22935591` [light desktop](evidence/admin-principals-01a2c505-9012-77d7-a078-148e22935591.png) · [dark desktop](evidence/admin-principals-01a2c505-9012-77d7-a078-148e22935591-dark.png) · [light 390px](evidence/admin-principals-01a2c505-9012-77d7-a078-148e22935591-390.png) · [dark 390px](evidence/admin-principals-01a2c505-9012-77d7-a078-148e22935591-dark-390.png)
- `/Feedback/01a2c4fa-d6f0-7e87-a51b-0b775b2d9a19` [light desktop](evidence/feedback-01a2c4fa-d6f0-7e87-a51b-0b775b2d9a19.png) · [dark desktop](evidence/feedback-01a2c4fa-d6f0-7e87-a51b-0b775b2d9a19-dark.png) · [light 390px](evidence/feedback-01a2c4fa-d6f0-7e87-a51b-0b775b2d9a19-390.png) · [dark 390px](evidence/feedback-01a2c4fa-d6f0-7e87-a51b-0b775b2d9a19-dark-390.png)
- `/Admin/Feedback/01a2c505-d221-750e-b31c-65660b9627e1` [light desktop](evidence/admin-feedback-01a2c505-d221-750e-b31c-65660b9627e1.png) · [dark desktop](evidence/admin-feedback-01a2c505-d221-750e-b31c-65660b9627e1-dark.png) · [light 390px](evidence/admin-feedback-01a2c505-d221-750e-b31c-65660b9627e1-390.png) · [dark 390px](evidence/admin-feedback-01a2c505-d221-750e-b31c-65660b9627e1-dark-390.png)
- [Ask Tag on Profile](evidence/ask-tag.png)

[Evidence notes](evidence/readme.md)

#### Gates

- `./bin/dev build` passed with zero warnings and errors after shortening the catalog usage snippet to meet TWA0038.
- `./bin/dev test` with the following ten files in one call passed all nine groups. The two AI partial files share a class. The first file is a standalone runfile. The others are project tests without the runfile guard, selected by class through the CLI.
  - `source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/ai-page-answer-scope-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/ai-page-assistant-draft-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/assistant-settings-placement-render-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/admin-authentication-page-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/setup-page-render-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/microsoft-administration-render-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/profiles/profile-page-prefill-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-page-contract-tests.cs` passed.
- `./bin/dev lint-skills` passed all 17 skills and the evaluation files using the pinned Vally 0.19.0 after fitting the forms guidance within the line limit.
- `./bin/dev check-version` passed for 2.0.0-beta.51.
- `./bin/dev template-smoke` passed the default generated app, its build, standalone tests and Jaribu projects.
- `ganda repo audit --fix` passed with 50 checks passed and zero failures. Warnings remained for build-settings, gitignore-scope, workflow-settings and written-paths (42 unmatched paths).


#### Resume gates

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test` selected the following five project files in one call. All four groups passed. The AI partials share one class. None has the standalone runfile guard.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/ai-page-answer-scope-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/ai-page-assistant-draft-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/assistant-settings-placement-render-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/profiles/profile-page-prefill-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-page-contract-tests.cs` passed.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings (build-settings, gitignore-scope, workflow-settings and written-paths with 45 unmatched paths).

#### Round 1 fix gates

Smoke — With the first Administrator on the disposable database, open Profile, an editable role and the principal detail. File feedback and follow its permalink as both filer and administrator. Use Ask Tag on Chat target. The redaction test supplies stored test keys without contacting a provider.

Expect — Each independent role editor has its own card. The principal, role and feedback actions follow the fields they save. The Profile title stays visible while loading. Both tags contain [redacted] and omit the suffix.

I inspected the 20 light and dark page captures at 1360px and 390px and the Ask Tag highlight. Playwright measured 8px above and 24px below both Profile section descriptions, 24px after each 1px action divider and no nested cards or action overflow.

- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test` ran these four project files together using the files parameter. All four groups passed.
  - `tests/container-apps/web/web-spa-playwright-tests/role-pages-playwright-tests.cs` passed.
  - `tests/container-apps/web/web-spa-playwright-tests/page-context-redaction-playwright-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-detail-dirty-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/profiles/profile-page-prefill-tests.cs` passed.

- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings (build-settings, gitignore-scope, workflow-settings and written-paths with 42 unmatched paths).

#### Round 2 fix gates

Smoke — Open the role, principal and feedback admin routes above at 1360px and 390px in light and dark themes. Open [a missing role](evidence/admin-roles-99999999-9999-4999-8999-999999999999.png) and compare Profile descriptions.

Expect — Card titles align with the first field or paragraph. Loading still uses the GetRole spinners. A 404 leaves the error message and one Role card with no empty editors.

- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-detail-dirty-tests.cs` passed the integration group including the missing-role render test. This project file has no standalone runfile guard.
- `Postgres__UseDataVolume=false DcpPublisher__RandomizePorts=true ./bin/dev run` and Playwright CLI passed. I inspected all 12 refreshed captures and the missing-role screenshot. All 15 cards measured 16px from title to content in every variant. The action gaps measured 24px with no overflow or nested cards. Both Profile descriptions retained 8px above and 24px below. The missing role showed one card.
- `ganda repo audit --fix` passed 50 checks with zero failures and four warnings (build-settings, gitignore-scope, workflow-settings and written-paths with 42 unmatched paths).

#### Review disposition

Clean after three rounds (effort 2, axis general). All eight findings are fixed: 3 bugs (M1, M2, M4), 3 suggestions (M3, M6, M7) and 2 nits (M5, M8). None are open or `wontfix`. See `review/review-framework.md` and `review/round-3/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Round 2: Blocked — open M7, M8
- Round 3: Done
