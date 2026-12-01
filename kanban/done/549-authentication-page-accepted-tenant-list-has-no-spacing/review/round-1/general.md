# Round 1 — general
**Date:** 2026-12-01
**Scope reviewed:** branch vs master: `AuthenticationPage.razor`, `AuthenticationPage.razor.cs`,
new `AuthenticationPage.razor.css`, kitchen evidence and `## Results`.

## Summary

The change wraps the accepted-tenant controls in a native `.authentication-tenants` flex column
with two `__entry` rows, an unbulleted `__list`, the error span, and the help paragraph. Isolated
CSS anchors on those native wrappers and reaches `fluent-field` / `fluent-button` with
`::deep >`. This is the same pattern `FormField.razor.css` and `FilterSelect.razor.css` use.
Gaps are `--twe-space-3` (rows and blocks) and `--twe-space-2` (list rows). Risk is low: the
change is markup and CSS only, and every `data-qa` hook, handler, and `Disabled=@TenantEditorsDisabled`
binding is unchanged.

Checked against each requirement:

- Two entry rows with the input growing and the button at natural width: `flex: 1 1 16rem` on
  `fluent-field`, `flex: 0 0 auto` on `fluent-button`. `Width="100%"` was removed from both
  inputs because FluentTextInput writes it inline, and the page Design region says why. Met.
- Gaps between rows, list, error, and help use tokens, with no literal pixel gaps. Met. The
  `16rem` flex basis is a control size, not spacing, and the CSS comment says so.
- List rows have no bullet or indent, the text and Remove are centered on one line with a gap.
  Met (`list-style: none`, `padding: 0`, `align-items: center`). An empty list is hidden with
  `:not(:has(> li))`, so no double gap appears in Any-tenant mode.
- Narrow wrap without overflow: both rows use `flex-wrap: wrap`, `min-width: min(100%, 16rem)`,
  and `overflow-wrap: anywhere` on the tenant text and help. The 390px screenshot confirms it,
  and Results records scrollWidth 390. Met.
- `tw-blazor-css-strategy`: isolation file, native anchor plus `::deep`, no `<style>`, no inline
  `style`. The `:not(:defined)` reserve rule follows rule 7 and uses the same
  `calc(var(--twe-space-6) + var(--twe-space-2))` height as FilterSelect and FilterBar. Met.
- fluentui-mcp check: the Session records that the tool was unavailable and that the implementer
  reasoned from the FluentUI 5.1 package instead (inline px gaps, no token input). Native flex is
  a defensible choice under the CSS strategy regardless. I could not re-check this with the
  fluent-ui MCP in this session (the permission was denied), so this item is accepted on the
  recorded reasoning.
- Design regions in `.razor` and `.razor.cs` were updated to say that this page now has one
  page-local stylesheet.

The goal restatement matches the task. No misread.

Recorded gates: `dev build` 0/0, the four admin authentication page test classes passed
(3 + 7 + 4 + 2), and `ganda repo audit` passed. These cover a markup and CSS change. The
default-variant template smoke is the PR CI gate.

## Issues

None.
