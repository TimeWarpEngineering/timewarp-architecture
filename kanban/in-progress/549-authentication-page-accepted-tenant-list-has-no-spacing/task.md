# Authentication page accepted tenant list has no spacing

## Description

On `/Admin/Authentication`, the "Accepted tenant list" field stacks its controls with no gap.
The domain input, the "Look up" button, the tenant id input, and the "Add tenant id" button
touch each other vertically. Every other field on the page has normal spacing.

The markup is in
`source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor`,
inside `<FormField Label="Accepted tenant list" …>`. The four controls, the `<ul data-qa="AcceptedTenants">`,
the error span, and the help paragraph are direct children of the one `FormField` with no layout
wrapper. The page has no `AuthenticationPage.razor.css`.

## Requirements

- Lay the field out as two entry rows: domain input with "Look up" beside it, and tenant id
  input with "Add tenant id" beside it. Each input fills the row and the button keeps its
  natural width.
- Put a gap between the two rows, and between the rows, the tenant list, the error message,
  and the help text. Use the spacing design tokens the rest of the app uses, not literal pixels.
- In the tenant list, each row shows the tenant text and its "Remove" button on one line,
  vertically centered, with a gap between them. Drop the bullet marker and the list indent so
  the rows line up with the inputs above.
- The rows wrap or stack on a narrow viewport and do not overflow.
- Follow `tw-blazor-css-strategy`: component CSS isolation (`AuthenticationPage.razor.css`), a
  native-element anchor plus targeted `::deep` for FluentUI children, no `<style>` element, and
  no inline `style` attributes. Check FluentUI v5 layout components with the `fluentui-mcp`
  tool before choosing between `FluentStack` and plain CSS.
- Keep every existing `data-qa` attribute, the handlers, and the disabled behavior unchanged.

## Checklist

- [ ] Add layout wrappers and isolated CSS for the accepted tenant field
- [ ] Entry rows: input and button side by side, with a gap between rows
- [ ] Tenant list rows: no bullet, aligned, gap before "Remove"
- [ ] Existing page tests for `AuthenticationPage` still pass
- [ ] `dev build` is 0 warnings and 0 errors
- [ ] Screenshot of the field at desktop and narrow width in `## Results`

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-01)

## Notes

Reported by Steven 2026-12-01 from arch.timewarp.work with a screenshot: "the Accepted tenant
list has no spacing".

Do not run the Aspire AppHost in the worker. Use the shared `InteractiveHtmlRenderer` page-test
host or a Playwright test file for the screenshot.
