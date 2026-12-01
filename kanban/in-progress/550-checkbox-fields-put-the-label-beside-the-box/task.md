# Checkbox fields put the label beside the box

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

- [ ] FluentUI v5 `FluentCheckbox` label API checked
- [ ] Shared checkbox field component with isolated CSS
- [ ] Authentication page: both checkboxes moved
- [ ] Profile page: "Notifications" moved
- [ ] Feedback page: "Email me a copy" moved
- [ ] "Show closed" and the role checkboxes compared with the new look
- [ ] Design system catalog entry
- [ ] Guard against `FormField` wrapping a lone checkbox, or the reason there is none
- [ ] Page tests for the three pages still pass; label click toggles the box in a test
- [ ] `dev build` is 0 warnings and 0 errors
- [ ] Screenshots of `/Profile`, `/Admin/Authentication`, and the catalog entry in `## Results`

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-01)

## Notes

Reported by Steven 2026-12-01 with screenshots of `/Profile` and `/Admin/Authentication`: "the
checkboxes on the site don't align with the label", "I assume anywhere else we use it also", and
"the checkbox isn't on the design system that I could see". He gave an example of the wanted
form: box left, bold label beside it, muted hint below the label.

For screenshots, do not run this worktree's Aspire AppHost: worktree AppHosts share user secrets
with the main checkout, and a worker run has rewritten the local postgres password before. Use
the shared `InteractiveHtmlRenderer` page-test host or a Playwright test file. If the evidence
gate needs a running app, stop and say so in `## Session`.
