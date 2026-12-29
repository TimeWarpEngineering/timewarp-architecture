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

- [x] Directory sync page in web-spa with its contracts, handlers and state
- [x] Setup guide in web-spa; the server keeps only the sign-in round trip
- [x] Delete `directory-page.cs`'s HTML, `entra-provisioning-guide.cs` and what only they used
- [x] Remove the special menu entry in `NavMenu.razor`
- [x] The analyzer, with tests, and its diagnostic in `AnalyzerReleases.Unshipped.md`
- [x] Move the tests that read the HTML string to the contracts and the rendered pages; lose none of the cases
- [x] Browser test: open each page from the menu and from Authentication, and assert that the banner and the menu are there
- [x] Update `skills/tw-deploy/references/entra-provisioning.md`
- [x] Screenshots of the whole browser window, light, dark and narrow, next to one of Principals for comparison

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

## Resume note

2026-12-29

```text
Resume note, 2026-12-29, after the walk parked at the evidence gate. The coordinating session looked at the screenshots and the diff of 03bc3703f. The app shell, the menu, the breadcrumb, the theme and TWA0059 are right: keep them. Do the three parts below. First copy parts 1 and 2 into `task.md` under Requirements as `### Send-back 2026-12-29`, so the reviewer checks them too.

## 1. Directory sync is still not built like the pages beside it

The card asks for the conventions of the neighbouring pages (contracts, state actions). The HTML is gone, but the page still talks to a hand-written form endpoint through a JavaScript `fetch`, and one state action carries both features with string arguments: `ReadMicrosoft("", "preview")`, where an empty step means "directory".

- Make Directory sync a feature slice like `features/admin/principals`: one contract each for reading the page, reading people (preview) and applying, with the usual route, permission, validator, handler and typed state actions. Directory sync needs nothing that only a JavaScript call can do.
- Keep it closed to agent tokens and to the agent and command-palette catalogs, checked on the server: browser session with `settings.write` only.
- Writes keep protection against cross-site requests at least as strong as the other administrator writes have.
- Use types instead of strings for the group of a row (Lock, Unlock, New, Changed, Skipped) and for the changes. Do not join changes with line breaks and split them in the page.
- Give Directory sync and the setup guide a state each. An action on one must not clear the other.
- The setup guide may keep a browser request where its one-use cookie or the Microsoft round trip needs it. Give it typed steps, and say in the Design region why it is an exception.

## 2. The pages are cramped and hard to scan

Compare with Principals and Authentication and use the same design system parts.

- Directory sync: the buttons touch the text above them; a person's email, reason and changes run together with the next group; the groups are bare `<details>` triangles. Give each group a clear heading with its count, and each person a row with the tick, name, email, details and reason visibly together. Three hundred people must be easy to scan.
- Run history shows `2026-12-29T08:20:00.0000000+00:00`. Show dates the way the other administrator pages do.
- Setup guide: it is walls of text with configuration keys. Show the current settings as labelled values (client, authority, home organization, accepted organizations, status), and put the one next step first with its button or instruction. Move the background text below it. Keep every fact.
- The menu highlights "Microsoft 365 sign-in" on `/admin/microsoft-365` but not on `/admin/entra-provisioning?guide=start`, which is the same page. Highlight it at both, or have one address with the other redirecting to it.

## 3. The evidence gate

It wants every changed UI file covered and named exactly by its rule. It refused these: `NavMenu.razor` (nav-menu.png), `DirectorySyncPage.razor` (directory-sync-page.png) and the route `/admin/entra-provisioning?guide=plan` (admin-entra-provisioning-guide-plan.png), and two more it did not print.

- Save `nav-menu.png`, `directory-sync-page.png` and `microsoft-setup-page.png` under those names, plus a screenshot of the guide's plan step under the name above, with synthetic data.
- One readme line per file. In a `covers` clause, use plain names such as `NavMenu, DirectorySyncPage`, without file extensions and without text after them.
- Do not report Done until every changed .razor, .razor.cs, .razor.css and .ts file is covered by such a name.
- Retake all screenshots after part 2. Include the preview with a few hundred synthetic people, light, dark and 390 px.
```
