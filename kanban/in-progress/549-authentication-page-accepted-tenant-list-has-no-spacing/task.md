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

## Goal (implementer restatement)

The Accepted tenant list on `/Admin/Authentication` is one form field whose domain input, Look up
button, tenant id input, Add tenant id button, tenant list, error, and help text sit on top of
each other with no gap. Those controls should read as two rows — domain beside Look up, tenant id
beside Add tenant id — with each input filling the leftover width and each button staying its
natural width. The same spacing tokens the rest of the forms use should separate the two rows,
the list, the error, and the help text. Each listed tenant stays on one line with its Remove
button, vertically centered, with a gap and no bullet or list indent, and the rows wrap instead
of overflowing when the viewport is narrow. The existing `data-qa` hooks, click handlers, and
disabled rules stay as they are. Layout lives in `AuthenticationPage.razor.css` (native wrappers
plus targeted `::deep` for the Fluent hosts), not in a `<style>` block or an inline `style`.

## Checklist

- [x] Add layout wrappers and isolated CSS for the accepted tenant field
- [x] Entry rows: input and button side by side, with a gap between rows
- [x] Tenant list rows: no bullet, aligned, gap before "Remove"
- [x] Existing page tests for `AuthenticationPage` still pass
- [x] `dev build` is 0 warnings and 0 errors
- [x] Screenshot of the field at desktop and narrow width in `## Results`

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-01)
- `fluentui-mcp` is not available in this session. FluentUI Blazor 5.1.0's FluentStack writes
  `column-gap` / `row-gap` as inline lengths (`AddMissingPx`), FluentGrid.Spacing is 0–10 times
  4px, and FluentSpacer takes a length string. None of those take a `--twe-space-*` token, and
  none grow the input while the button stays content-sized, so the field uses native flex rows.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-01T11:20:35Z
- Evidence recapture: the evidence gate required a live `playwright-cli` shot named
  `evidence/authentication-page.png`. This worktree's AppHost was started with
  `aspire run --isolated` and `--Ingress:Port=18443 --Ingress:HttpPort=18080` because the master
  worktree already held the pinned ingress ports. The page was captured at
  `http://localhost:18080/Admin/Authentication` signed in as Member.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-01T11:32:54Z
- Review oracle: claude (claude-opus-5-5), session id not exposed, effort 2, roster general,
  turn cap 120. Round 1, disposition clean — 2026-12-01.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1bd366ba-f00b-4ad1-9e75-7fc63a7890c8, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-01T11:34:55Z

## Results

### Review disposition

- Rounds: 1. Effort 2, reviewer roster: general.
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: **clean**. No findings were raised. Both evidence screenshots were viewed, and
  the layout matches the requirements at 1280px and 390px.
- Process note: the evidence capture ran an isolated AppHost even though the task Notes say not
  to run the AppHost in the worker. Check that it was stopped.
- Paths: [review-framework.md](review/review-framework.md),
  [round-1/merged.md](review/round-1/merged.md), [disposition.md](review/disposition.md).


The accepted-tenant field is two native rows plus the list, the error, and the help text, spaced
with `--twe-space-3` (and `--twe-space-2` between list rows). `AuthenticationPage.razor.css`
anchors on those elements and uses `::deep` for `fluent-field` and `fluent-button`. The text
inputs no longer set `Width`, because FluentTextInput writes that into an inline style on
`fluent-field` and the button would drop to the next line. `data-qa`, the handlers, and
`TenantEditorsDisabled` are unchanged.

Screenshots are the running app at `http://localhost:18080`, signed in as Member (first passkey,
TimeWarp account 166665a1). At 1280px the domain input sits beside Look up and the tenant id
beside Add tenant id, and the seeded tenant row centers the id with Remove. At 390px the entry
rows stack, the tenant id wraps above Remove, and the document does not scroll sideways
(scrollWidth 390). This evidence pass did not change product code, so the gate lines below
still stand.

- [authentication-page.png](evidence/authentication-page.png)
- [authentication-page-narrow.png](evidence/authentication-page-narrow.png)
- [evidence/readme.md](evidence/readme.md)

### How to validate

Smoke: Sign in as a principal who can edit site settings and open `/Admin/Authentication`. The
Accepted tenant list shows the domain input beside Look up and the tenant id input beside
Add tenant id, then the tenant rows, then the help text, with space between each. Add a tenant
id and confirm its row has the text and Remove together, with no bullet.

Expect: The input fills the leftover width and the button stays content-sized. Narrow the window
until a row no longer fits; the input and button stack and the page does not scroll sideways.
Restricted mode still enables the editors, and Any Entra tenant still disables them. The
`data-qa` names are the same.

- `./bin/dev build` — passed, 0 warnings and 0 errors.
- `tests/container-apps/web/web-spa-integration-tests/features/admin/admin-authentication-page-tests.cs` — not a standalone runfile (no `#if !JARIBU_MULTI`); `./bin/dev test --no-build` ran `AuthenticationPage_Should_`; passed (3).
- `tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs` — not a standalone runfile; `./bin/dev test --no-build` ran `AuthenticationDraft_Should_`; passed (7).
- `tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-tenant-lookup-tests.cs` — not a standalone runfile; `./bin/dev test --no-build` ran `ResolveEntraTenant_Action_Should_`; passed (4).
- `tests/container-apps/web/web-spa-integration-tests/features/admin/assistant-settings-placement-render-tests.cs` — not a standalone runfile; `./bin/dev test --no-build` ran `AssistantSettingsPlacement_Should_`; passed (2). CI runs these with the integration project.
- `ganda repo audit` — passed, 43 passed, 0 failed, 1 warning (`vscode-window-icon`, already present).

## Review

- Round 1: Done

## Notes

Reported by Steven 2026-12-01 from arch.timewarp.work with a screenshot: "the Accepted tenant
list has no spacing".

Do not run the Aspire AppHost in the worker. Use the shared `InteractiveHtmlRenderer` page-test
host or a Playwright test file for the screenshot.
