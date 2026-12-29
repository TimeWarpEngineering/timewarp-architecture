# Rebuild Directory sync and the Microsoft 365 setup guide as normal app pages

## Description

Two administrator pages are written as HTML strings in web-server instead of as pages of the
app. They show no banner, no menu, no breadcrumb and no account menu, and they carry their own
colors, buttons and spacing. Steven opened Directory sync on 2026-12-29 and saw a bare page.

| Page | Where the HTML is written |
|---|---|
| `/admin/directory-sync` (task 676) | `web-server/directory-sync/directory-page.cs` |
| `/admin/entra-provisioning?guide=…` (Microsoft 365 setup guide) | `web-server/entra-provisioning-guide.cs` |

These are the only two whole HTML pages that server code writes. Rebuild both in web-spa, the
way every other administrator page is built, and make the build refuse a third one.

What the pages do does not change. Their looks and their structure do.

## Propagation

required

## Requirements

### Both pages

- They use the app shell (`TimeWarpPage`), the breadcrumb, the design system parts and tokens,
  and the theme the person chose. No page-local colors or button styles.
- They follow the conventions of the pages beside them: contracts, state actions, generated
  page registry and navigation, typed permissions, loading and error states. Compare with
  Principals and Authentication.
- Moving to and from them inside the app does not reload the app.
- Light, dark and a 390 pixel wide screen.

### Directory sync

- The rules of task 676 stay: by hand only, nothing runs automatically, preview first, only
  ticked rows are applied, the preview key binds the choices to the administrator and tenant,
  a stale or expired preview is refused, two runs at once are refused, and the messages for
  missing consent, an expired secret and an incomplete read.
- It stays closed to agent tokens: a browser session with `settings.write` only, checked on the
  server for reading, preview and apply.
- The menu entry comes from the page registry like the others, and still appears only when
  directory sync is configured and Microsoft 365 sign-in is offered. Remove the special case in
  `NavMenu.razor`.
- The preview has to stay readable with a few hundred people: groups with counts, and the locks
  easy to find.
- Run history names the administrator who ran it, not only an account id.

### Microsoft 365 setup guide

- The sign-in at Microsoft leaves the app and comes back through a form post. That part stays on
  the server with its present protections: the one-use handle, the fresh permission check, the
  saved policy version and the antiforgery check. After it, the person lands on the app page at
  the right step.
- No token and no secret reaches the browser.
- The JSON protocol without `guide` keeps working for its present callers.

### So that it does not happen again

- A build error for a whole HTML page in server code: an HTML content type passed to a result or
  response, or a document string. The message says to make a page in web-spa. After this card
  there is no exception left, so add no exception list.

## Checklist

- [ ] Directory sync page in web-spa with its contracts, handlers and state
- [ ] Setup guide in web-spa; the server keeps only the sign-in round trip
- [ ] Delete `directory-page.cs`'s HTML, `entra-provisioning-guide.cs` and what only they used
- [ ] Remove the special menu entry in `NavMenu.razor`
- [ ] The analyzer, with tests, and its diagnostic in `AnalyzerReleases.Unshipped.md`
- [ ] Move the tests that read the HTML string to the contracts and the rendered pages; lose none of the cases
- [ ] Browser test: open each page from the menu and from Authentication, and assert that the banner and the menu are there
- [ ] Update `skills/tw-deploy/references/entra-provisioning.md`
- [ ] Screenshots of the whole browser window, light, dark and narrow, next to one of Principals for comparison

## Notes

- Why nobody caught it: the screenshots of task 676 show the bare page, and six review rounds
  compared them with the task text only. The reviewer of this card should compare each screenshot
  with the Principals page.
- Task 717 (passkeys and address changes) may be running. It should not touch these files apart
  from shared registration code.

## Out of scope

- Changing what the sync reads, matches, locks or stores
- Any scheduled sync

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-29), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058
