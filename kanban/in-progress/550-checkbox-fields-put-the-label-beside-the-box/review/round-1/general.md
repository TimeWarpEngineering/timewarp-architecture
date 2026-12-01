# Round 1 — general
**Date:** 2026-12-01
**Scope reviewed:** branch vs `master`. Product: `CheckboxField.razor` / `.razor.css`, `FormField.razor` Design region, the four call sites (`AuthenticationPage.razor` x2, `ProfilePage.razor`, `FeedbackListPage.razor`), `CheckboxesSample.razor` / `.razor.css`, `design-system-parts.cs`, `form-field-checkbox-analyzer.cs` (TWA0052), `AnalyzerReleases.Unshipped.md`, `skills/tw-blazor/SKILL.md`. Tests: analyzer tests, CheckboxField render tests, design-system page contract test delta, CheckboxField Playwright test. Evidence: six screenshots and `evidence/readme.md`.

## Summary

The change adds `CheckboxField`, a native-root form row that renders FluentUI v5
`FluentCheckbox` with its own `Label` and `LabelPosition.After`. It keeps what `FormField`
gives a field: `Span`, the Ask Tag field mark, the `Field` / `AgentFilled` Agent badge, and
unmatched attributes. It moves all four stacked call sites to the new component, adds a
`/DesignSystem/checkboxes` entry, and adds convention analyzer TWA0052 against a `FormField`
that wraps a lone `FluentCheckbox`. The `FormField` Design region and `tw-blazor` document the
rule. The CSS follows `tw-blazor-css-strategy`: isolated CSS, `::deep` anchored on the stamped
row, a `:not(:defined)` first-paint rule, and no `<style>` or inline style. The Playwright test
proves the label sits beside the box, is vertically centered within 4px, gives the accessible
name through `for` / `aria-labelledby` with no `aria-label`, toggles on click, and puts the hint
within 1.5px of the label's left edge. Bindings, `Field` names, `Disabled`, and `data-qa` are
kept at every call site. On Feedback, `data-qa="FeedbackEmailCopy"` now sits on the
CheckboxField root rather than on the `fluent-checkbox` host. No existing test used that
selector, and the new Playwright test targets the root. Risk is low. I found one nit.

The recorded `## Results` gates cover the change: build, analyzer tests (10/10), render tests
(3/3), the touched page tests, the design-system contract and coverage tests, Playwright (1/1),
`lint-skills`, and audit. I ran no gate and no targeted command.

Checked and not raised:

- The analyzer tests use hand-written Razor-shaped trees (including a `#line`-mapped variant)
  rather than real Razor compiler output. That follows the other convention analyzers in this
  project. The matching (`OpenComponent<T>`, `ChildContent` via `AddComponentParameter` /
  `AddAttribute`, nested lambdas skipped) fits what the Razor generator emits for
  `@bind-Value` children.
- The inline `FluentCheckbox` sites (`FeedbackAdminListPage`, `PrincipalDetailPage`,
  `PermissionTree`) were left alone as the task allows. No other `FormField` + `FluentCheckbox`
  site remains under `source/`.
- The `ValueExpression` fallback (`() => Value`) keeps one-way `Value` use (the catalog sample)
  safe inside an `EditContext`. `@bind-Value` call sites still pass their real expression.

## Issues

### Issue 1 — Severity: nit
- File: source/container-apps/web/projects/web-spa/features/design-system/samples/FormsSample.razor:10
- Description: The Forms catalog card still lists the form components as "FormSection / FormField / FormGrid / FormActions". `skills/tw-blazor/SKILL.md` now names `CheckboxField` in the same sentence. The Forms card does not mention it, so a reader of `/DesignSystem/forms` (see `evidence/form-field.png`) is not pointed at the checkbox row component.
- Suggestion: Add `CheckboxField` to that sentence, or add a one-line pointer to the Checkboxes entry.
- Status: open
