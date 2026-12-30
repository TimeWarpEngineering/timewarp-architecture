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

## Session

2026-12-30 · Task 720 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T02:59:28Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T03:00:16Z
- Evidence gate: parked at the evidence gate: 1 of 15 changed UI files are not covered yet: missing source/container-apps/web/projects/web-spa/features/design-system/samples/FormsSample.razor (evidence/forms-sample.png)

### Page inventory and later build check

I checked the routed TimeWarpPage views and followed the form components into their callers. New Role and Role detail use RoleForm and RoleEditForm. Both put FormActions immediately after FormSection in a card, as does Feedback. The shared selector covers those three and Profile. Todo Item had an extra Card around TodoItemFormContainer, which already uses the card in FormContainer. Removing the outer card leaves the container's 24px column gap intact. Setup now uses Card for the guide and checklist. The other pages already use cards for their content sections.

A future Razor check could follow child fragments through EditForm, FormPrefillScope, authorization and conditionals. Flag section content outside Card or Section, nested cards, FormActions inside a FormSection, and a submit row outside its form's card. Test the computed divider and gap in a browser. Allow FormContainer's main wrapper and column gap (Todo Item), the catalog and usage panel on Design System, page introductions such as New Role, and inline controls such as Profile picture, Setup checklist items and Footer links row commands. The AI status banner is an IntegrationCard, not another section. A tag-only scan would miss the dynamic Design System samples and misreport Todo Item.

## Results

AI, Authentication, Footer links, Profile and Setup now use shared cards. FormSection draws a divider only before another form part or its actions, with 24px on each side. Each Answer scope editor keeps its own save row. Todo Item uses the single card already provided by FormContainer. The Blazor skill, component guidance and two-part Forms sample show the same rule.

### How to validate

Smoke — Run `Postgres__UseDataVolume=false DcpPublisher__RandomizePorts=true ./bin/dev run`. Register the first administrator with a passkey. Give this test account the Developer role for Design System and Todo Item. Open the routes below at 1360px and 390px in both themes. Check New Role, an editable Role detail and Feedback too.

Expect — Each section has one card. A divider separates adjacent parts and precedes the buttons with 24px of space on each side. A final group without actions has no trailing divider. The buttons stay inside their card when wrapping. Todo Item retains one 24px gap without a divider.

Playwright CLI used a virtual passkey and an ephemeral PostgreSQL database. I added Developer to that local account in the test database. I inspected all 28 captures and checked card nesting and action bounds in the DOM. No nested shared card or overflowing action row appeared. New Role, Administrator Role detail and Feedback each measured 24px below a 1px divider at both widths. Todo Item measured 24px with no border.

#### Evidence

- `/Admin/AI` [light](evidence/admin-ai.png), [dark](evidence/admin-ai-dark.png), [light 390px](evidence/admin-ai-390.png), [dark 390px](evidence/admin-ai-dark-390.png)
- `/Admin/Authentication` [light](evidence/admin-authentication.png), [dark](evidence/admin-authentication-dark.png), [light 390px](evidence/admin-authentication-390.png), [dark 390px](evidence/admin-authentication-dark-390.png)
- `/Admin/FooterLinks` [light](evidence/admin-footerlinks.png), [dark](evidence/admin-footerlinks-dark.png), [light 390px](evidence/admin-footerlinks-390.png), [dark 390px](evidence/admin-footerlinks-dark-390.png)
- `/Admin/Setup` [light](evidence/admin-setup.png), [dark](evidence/admin-setup-dark.png), [light 390px](evidence/admin-setup-390.png), [dark 390px](evidence/admin-setup-dark-390.png)
- `/Profile` [light](evidence/profile.png), [dark](evidence/profile-dark.png), [light 390px](evidence/profile-390.png), [dark 390px](evidence/profile-dark-390.png)
- `/DesignSystem/forms` [light](evidence/designsystem-forms.png), [dark](evidence/designsystem-forms-dark.png), [light 390px](evidence/designsystem-forms-390.png), [dark 390px](evidence/designsystem-forms-dark-390.png)
- `/todoitems/11111111-1111-1111-1111-111111111111` [light](evidence/todoitems-11111111-1111-1111-1111-111111111111.png), [dark](evidence/todoitems-11111111-1111-1111-1111-111111111111-dark.png), [light 390px](evidence/todoitems-11111111-1111-1111-1111-111111111111-390.png), [dark 390px](evidence/todoitems-11111111-1111-1111-1111-111111111111-dark-390.png)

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

## Blocked

2026-12-30: parked at the evidence gate: 1 of 15 changed UI files are not covered yet: missing source/container-apps/web/projects/web-spa/features/design-system/samples/FormsSample.razor (evidence/forms-sample.png)
