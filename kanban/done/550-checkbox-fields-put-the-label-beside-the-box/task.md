# Checkbox fields put the label beside the box

## Goal (implementer restatement)

- **Goal:** Replace stacked `<FormField><FluentCheckbox /></FormField>` usage with a shared `CheckboxField` form component that puts the checkbox on the left, its label beside it (vertically centered), and an optional helper hint aligned under the label's left edge; catalog it in `/DesignSystem`; and guard against future `FormField` wrappers around a lone `FluentCheckbox` with a Roslyn convention analyzer.
- **Acceptance criteria:**
  1. `components/forms/CheckboxField.razor` + `CheckboxField.razor.css` renders a FluentUI v5 `FluentCheckbox` using its `Label` and `LabelPosition.After`, with `FormField` label typography/ink tokens, `twe-type-helper` hint aligned under the label, spacing tokens only, no `<style>` or inline `style`, `Span` support for `FormGrid`, `AskTagMark.FieldKind`, `Field`/`AgentFilled` Agent badge inside `FormPrefillScope`, `Disabled`, and unmatched attributes (`data-qa`). Clicking the label toggles the box and provides the accessible name without repeating `AriaLabel`.
  2. All four stacked call sites (`AuthenticationPage.razor` x2, `ProfilePage.razor`, `FeedbackListPage.razor`) use `CheckboxField` while preserving bindings, `Field`, `Disabled`, and `data-qa`.
  3. Existing inline `FluentCheckbox` sites (`FeedbackAdminListPage.razor` "Show closed" and `PrincipalDetailPage.razor` role checkboxes) are checked against the new look and left alone if they match.
  4. `/DesignSystem` includes a `Checkboxes` entry (`CheckboxesSample.razor`) showing checked, unchecked, disabled, and hinted rows.
  5. Convention analyzer `TWA0052` flags any `FormField` whose only control is a `FluentCheckbox` (with unit tests), and `FormField.razor` Design region + `skills/tw-blazor/SKILL.md` document the rule.
  6. Unit/render tests, analyzer tests, and Playwright tests (including label-click toggle and layout alignment) pass; screenshots of `/Profile`, `/Admin/Authentication`, `/Feedback`, and `/DesignSystem/checkboxes` are saved under `evidence/` with `evidence/readme.md` and linked in `## Results`.
  7. `./bin/dev build` (0 warnings, 0 errors), targeted tests, `dev lint-skills`, and `ganda repo audit` pass before committing and pushing.

## Description

A checkbox inside a form shows its label on one line and the box alone on the next line. It
reads as a text field whose input happens to be a small square. Seen on `/Profile`
("Notifications") and `/Admin/Authentication` ("Offer Microsoft 365 sign-in", "Allow first-time
Microsoft 365 bootstrap").

The cause is the call-site pattern, not a style bug. Each site wraps a bare `FluentCheckbox`
(no `Label`) in `<FormField Label="…">`, and `FormField` always stacks label above control.
There is no shared checkbox component, and the design system catalog
(`features/design-system/`) has no checkbox entry, so nothing shows the intended form.

Call sites under `source/container-apps/web/projects/web-spa/`:

- `features/admin/site-settings/pages/AuthenticationPage.razor` (two)
- `features/profiles/pages/ProfilePage.razor` ("Notifications")
- `features/feedback/pages/FeedbackListPage.razor` ("Email me a copy")

These already pass `Label` to `FluentCheckbox` and sit beside the box. Check that they match the
new look and leave them alone if they do:

- `features/admin/feedback/pages/FeedbackAdminListPage.razor` ("Show closed", in a `FilterBar`)
- `features/admin/principals/pages/PrincipalDetailPage.razor` (role checkboxes)
- `components/elements/PermissionTree.razor` (its own grouped layout; out of scope)

## Requirements

- Add one shared form component in `components/forms/` for a checkbox row: the box on the
  left, the label to its right on the same line and vertically centered on the box, and an
  optional hint below that starts at the label's left edge, not under the box.

  ```text
  [x] Show on events page
      Make this event visible on your profile.
  ```

- Clicking the label toggles the box. The label is the accessible name, so a call site does not
  repeat the text in `AriaLabel`.
- The component fits in a `FormGrid` like `FormField` does (`Span`, full row by default) and
  keeps what `FormField` gives a field today: the Ask Tag field mark (`AskTagMark.FieldKind`),
  the `Field` / `AgentFilled` Agent badge inside a `FormPrefillScope`, `Disabled`, and unmatched
  attributes such as `data-qa`.
- The label uses the same type and ink tokens as a `FormField` label, and the hint uses
  `twe-type-helper`. Gaps come from the spacing tokens.
- Move the four stacked call sites to the new component. Keep their bindings, `Field` names,
  `Disabled` logic, and `data-qa` values.
- Add a checkbox entry to the design system catalog: checked, unchecked, disabled, and one with
  a hint.
- Follow `tw-blazor-css-strategy` (isolated CSS, native-root anchor, `::deep` or `::part()` for
  the Fluent host, no `<style>` element, no inline `style`). Check the FluentUI v5
  `FluentCheckbox` API with the `fluentui-mcp` tool first. Use its own `Label` and
  `LabelPosition` if they give the layout; do not patch FluentUI internals with script.
- Make the stacked form hard to write again. A `FormField` whose only control is a
  `FluentCheckbox` is the mistake. Prefer a convention analyzer or a build check over a comment.
  If neither is practical for Razor markup, say why in `## Results` and update the `FormField`
  Design region and the skill that owns form layout so the rule has one home.

## Checklist

- [x] FluentUI v5 `FluentCheckbox` label API checked
- [x] Shared checkbox field component with isolated CSS
- [x] Authentication page: both checkboxes moved
- [x] Profile page: "Notifications" moved
- [x] Feedback page: "Email me a copy" moved
- [x] "Show closed" and the role checkboxes compared with the new look
- [x] Design system catalog entry
- [x] Guard against `FormField` wrapping a lone checkbox, or the reason there is none
- [x] Page tests for the three pages still pass; label click toggles the box in a test
- [x] `dev build` is 0 warnings and 0 errors
- [x] Screenshots of `/Profile`, `/Admin/Authentication`, and the catalog entry in `## Results`

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-01)
- Implemented: 0fc4d923-488c-4415-b027-4714c9f5aaef (2026-12-01)
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-01T12:59:18Z
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-01T13:08:49Z
- Review oracle: tw-implementation-review, round 1, effort 3, roster general, reviewer Claude Code (claude-opus-5-5), session id not exposed to the oracle, turn cap 200. Disposition accepted-exceptions (0 open; M1 nit wontfix) — 2026-12-01
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 06c918bf-69a9-4943-b3f5-4dc72e1eef73, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-01T13:11:34Z

## Results

### Summary

- Checked FluentUI v5 `FluentCheckbox` via `fluent-ui-blazor` MCP (`get_component_details`) and assembly inspection: `FluentCheckbox` renders `<fluent-field label-position="after">` with `<label slot="label" for="<id>">` and `<fluent-checkbox id="<id>" slot="input">`, giving native label-click toggling and accessible naming (`aria-labelledby` + `for`) without repeating `AriaLabel`.
- Added shared `CheckboxField` (`source/container-apps/web/projects/web-spa/components/forms/CheckboxField.razor` and `CheckboxField.razor.css`) using isolated CSS, native root + targeted `::deep`, `--twe-space-*` / `--twe-text-body` / `--twe-ink` / `--twe-muted` / `twe-type-helper` tokens, `:not(:defined)` first-paint layout reservation, `FormGrid` `Span` (default 12), `AskTagMark.FieldKind`, `Field`/`AgentFilled` Agent badge inside `FormPrefillScope`, `Disabled`, `ValueExpression` fallback for one-way `Value` binding, and unmatched attribute splatting (`data-qa`).
- Moved all four stacked call sites from `<FormField><FluentCheckbox /></FormField>` to `<CheckboxField />`:
  - `AuthenticationPage.razor` ("Offer Microsoft 365 sign-in", "Allow first-time Microsoft 365 bootstrap")
  - `ProfilePage.razor` ("Notifications")
  - `FeedbackListPage.razor` ("Email me a copy")
- Checked existing inline `FluentCheckbox` call sites:
  - `FeedbackAdminListPage.razor` ("Show closed" in `FilterBar`, `LabelPosition.After`) already renders horizontally beside the box inside the filter toolbar; left unchanged.
  - `PrincipalDetailPage.razor` (role and principal agent-scope checkboxes in horizontal `FluentStack`) already pass `Label` with default `LabelPosition.After`; left unchanged.
  - `PermissionTree.razor` left out of scope as specified.
- Added the `Checkboxes` entry (`CheckboxesSample.razor` / `CheckboxesSample.razor.css`, slug `checkboxes`, group `Forms`) to `design-system-parts.cs` showing checked, unchecked, disabled, and hinted rows.
- Added Roslyn convention analyzer `TWA0052` (`FormFieldCheckboxAnalyzer` in `source/analyzers/timewarp-architecture-convention-analyzers/form-field-checkbox-analyzer.cs`, registered in `AnalyzerReleases.Unshipped.md`) flagging any `FormField` whose only control is a `FluentCheckbox` (allowing `ValidationMessage`), plus updated `FormField.razor`'s Design region and `skills/tw-blazor/SKILL.md` (`# Forms`).
- Captured browser screenshots via the in-process `HostGraphFactory.CreateWebAsync()` Playwright test (`checkbox-field-playwright-tests.cs`) without running the Aspire AppHost.

### Evidence

- [evidence/readme.md](evidence/readme.md)
- [evidence/checkbox-field.png](evidence/checkbox-field.png) — `/DesignSystem/checkboxes` (`CheckboxField` checked, unchecked, disabled, and hinted rows)
- [evidence/form-field.png](evidence/form-field.png) — `/DesignSystem/forms` (`FormField` reference view with stacked labels, Agent badge, and hints)
- [evidence/authentication-page.png](evidence/authentication-page.png) — `/Admin/Authentication` (both Microsoft 365 policy checkboxes beside their labels)
- [evidence/checkboxes-sample.png](evidence/checkboxes-sample.png) — `/DesignSystem/checkboxes` (full Checkboxes catalog entry and usage snippet)
- [evidence/feedback-list-page.png](evidence/feedback-list-page.png) — `/Feedback` (`Email me a copy` beside its label with profile email set)
- [evidence/profile-page.png](evidence/profile-page.png) — `/Profile` (`Notifications` checkbox beside its bold label)

### How to validate

- **Smoke:** Run `./bin/dev build`, `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/form-field-checkbox-analyzer-tests.cs`, `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/checkbox-field-render-tests.cs`, and `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/checkbox-field-playwright-tests.cs`.
- **Expect:** Build passes with 0 warnings and 0 errors (and `TWA0052` flags any `<FormField>` wrapping a lone `<FluentCheckbox>`). Render and analyzer tests pass. On `/Profile`, `/Admin/Authentication`, `/Feedback`, and `/DesignSystem/checkboxes`, each checkbox sits left of its vertically centered bold label, clicking the label toggles the checkbox, disabled rows ignore clicks, and the hint on `/DesignSystem/checkboxes` starts at the label's left edge rather than under the box.

### Gates

- `./bin/dev build` — passed (0 warnings, 0 errors; 103.3s)
- `./bin/dev test tests/analyzers/timewarp-architecture-analyzers-tests/form-field-checkbox-analyzer-tests.cs` — passed (10/10)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/checkbox-field-render-tests.cs` — passed (3/3)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/form-field-render-tests.cs` — passed
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/admin-authentication-page-tests.cs` — passed
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` — passed
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/profiles/profile-page-prefill-tests.cs` — passed
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/feedback/feedback-list-dirty-tests.cs` — passed
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-page-contract-tests.cs` — passed (6/6)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/design-system/design-system-catalog-coverage-tests.cs` — passed (2/2)
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/checkbox-field-playwright-tests.cs` — passed (1/1; 31.2s)
- `./bin/dev lint-skills` — passed (11/11 skills, eval.yaml valid)
- `ganda repo audit` — passed (43 passed, 0 failed, 1 warning: `vscode-window-icon`)

### Review

- **Rounds:** 1. **Effort:** 3 (by-diff, 1672 lines). **Roster:** general.
- **Final counts:** bug 0, suggestion 0, nit 1. Open 0, fixed 0, wontfix 1.
- **Disposition:** `accepted-exceptions`. M1 (nit): the `/DesignSystem/forms` card copy in `FormsSample.razor` does not name `CheckboxField`. Wontfix because the adjacent Checkboxes entry, `tw-blazor`, and TWA0052 already carry the rule.
- **Screenshots reviewed:** all six under `evidence/`. They are judged in `review/round-1/merged.md` `## Evidence`.
- **Gates:** the reviewer ran no gates and no targeted command. The implementer's recorded gates above cover the change.
- **Paths:** [review/review-framework.md](review/review-framework.md), [review/round-1/general.md](review/round-1/general.md), [review/round-1/merged.md](review/round-1/merged.md), [review/disposition.md](review/disposition.md)

## Review

- Round 1: Done

## Notes

Reported by Steven 2026-12-01 with screenshots of `/Profile` and `/Admin/Authentication`: "the
checkboxes on the site don't align with the label", "I assume anywhere else we use it also", and
"the checkbox isn't on the design system that I could see". He gave an example of the wanted
form: box left, bold label beside it, muted hint below the label.

For screenshots, do not run this worktree's Aspire AppHost: worktree AppHosts share user secrets
with the main checkout, and a worker run has rewritten the local postgres password before. Use
the shared `InteractiveHtmlRenderer` page-test host or a Playwright test file. If the evidence
gate needs a running app, stop and say so in `## Session`.
