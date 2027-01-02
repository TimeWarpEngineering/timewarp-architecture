# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c5dc00198b04247a7c5015818b331e8bed88a676..88add639a76c659131c57e20f321d2f62dfa543e
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 4 | 0 |
| suggestion | 1 | 4 | 0 |
| nit | 1 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:234

Violation in round 1: the WebServer -> MailInbound reference was refused by the package model. Fixed: the edge is now in AllowedEdges with a basis that states the task 752 decision. Results records the architecture conformance classes passing against the real solution with zero refused edges.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/developer/pages/MailExplorerPage.razor.css:5

Violation in round 1: .columns used an undefined spacing token, so the gap was 0. Fixed: it uses --twe-space-3, which tokens.css defines as 12px. The retaken desktop screenshots show the gap.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-capture.cs:61

Violation in round 1: sends made from a server circuit were not captured. Fixed: the separate capture cookie and the Request.Host part of the key are gone. The key is now the principal plus a per-sign-in identifier inside the identity ticket, which the forwarding handler already carries. The new integration test starts capture, sends through the real named client with a circuit context, and finds the message. The fallback for older tickets is broken; that is M10.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/mail/mail-explorer-tests.cs:16

Violation in round 1: clear, isolation and production exclusion had no real tests. Fixed: host-level tests now cover the Production page 404 and absent POST endpoint, anonymous and member denial, missing and cross-site fetch metadata, an organization header, an unknown operation, two administrators with separate sessions, and Clear. They are listed in Results.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/developer/pages/MailExplorerPage.razor:85

Opportunity in round 1: the HTML preview did not render ordinary HTML mail. Fixed: the original HTML is shown in an iframe with an empty sandbox, no referrer, an inert body and a default-src 'none' content policy. The hand-written tag filter is deleted. mail-explorer-html.png shows a styled heading, decoded entity, table and blocked remote image.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-capture.cs:89

Opportunity in round 1: the mail test route was a copied literal. Fixed: the check uses SendTestMail.Command.RouteTemplate.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-contracts/mail-explorer.cs:12

Opportunity in round 1: the action was a free string and a repeated Start gave a validation error. Fixed: a closed Operation enum is shared by page and server, undefined values return 400, and Start on an active session returns the current snapshot. The integration test covers both.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-session.cs:21

Opportunity in round 1: one static lock covered every session. Fixed: each session has its own single-slot bounded channel, released in a finally block, so sessions no longer wait on each other.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/developer/pages/MailExplorerPage.razor.css:16

Opportunity in round 1: message subjects rendered about as large as the page title. Fixed: h3 uses --twe-text-section-title (18px) at weight 600. The screenshots show a clear hierarchy.

### M10 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-capture.cs:76

Violation. The cookie-digest fallback for older sign-in tickets is unreachable because the lookup throws first. `authenticateResult.Properties?.Items[SessionProperty] is not string session` indexes a Dictionary, which throws KeyNotFoundException for a missing key instead of returning null. Trigger (produced): a developer signed in before taking this change still has a valid 24-hour sliding cookie and opens Developer -> Mail Explorer. Impact: the route middleware and the session POST both call OwnerAsync, so that administrator gets a server error until they sign in again. If another administrator has an active session, CaptureAsync also throws inside DevelopmentEmailSender.SendAsync for the older-ticket administrator, so their Admin mail test fails and a Feedback copy can be reported as not sent. The Design region and Results both say older tickets use a cookie digest, which is not true today. Targeted check and reason: a throwaway runfile round-tripped an AuthenticationTicket without the key through TicketSerializer and evaluated the same expression, to confirm the indexer behavior. It printed KeyNotFoundException: The given key 'MailExplorer.Session' was not present in the dictionary. Not reproduced in a browser. Fix: read it with Properties.GetString(SessionProperty) or Items.TryGetValue. Alternatively delete the fallback and return null for such tickets, then correct the Design region and Results. Recurrence: an integration test that starts capture with an identity ticket lacking the property.

### M11 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/752-add-a-development-mail-explorer-for-captured-messages-and-simulated-replies/work.md

Opportunity. The recorded template smoke does not cover the fix pass. Trigger (produced): `./bin/dev template-smoke` is listed only in the original gate record, and 'Round 1 fixes and validation' lists build, targeted tests, run and audit. The fix pass changed files that ship in generated apps: the sign-in event hook, endpoint mapping, page, contract, and a test that now depends on the principals fixture and the in-memory test server. AGENTS.md asks for dev template-smoke when template output changes, and the task requires generated-app smoke results. Impact: the smoke claim in Results describes older code. Reading template.json, I found no exclusion that would break the new test without PostgreSQL, so this is a gap in the record and not a known failure. Fix: run ./bin/dev template-smoke after the M10 fix and record the result under the fix-pass section. Recurrence: the CI smoke gate on the pull request.

### M12 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/source/features/mail-explorer.ts:2

Opportunity. The Purpose region says 'Keep capture cookies on the browser origin', but the fix pass removed the capture cookie. Trigger: anyone reading the module for intent. Impact: the region describes a mechanism that no longer exists, and Purpose regions are intent evidence in this repository. Fix: say the browser makes the same-origin exchange so its sign-in cookie and fetch metadata reach the server in both render modes. Recurrence: none needed.

## Evidence

- mail-explorer-page.png
- mail-explorer-html.png
- mail-explorer-phone.png
- developer-mail-explorer.png

## Reviewer summary

I reviewed the round 1 fix pass (56e7c83d0) at 88add639a. All nine earlier findings, M1 to M9, are fixed. The fix pass added one bug, and I raised one suggestion and one nit, so another fix pass is needed.

- M10 (bug): an administrator whose sign-in cookie predates this change gets a server error on Mail Explorer. The fix for M3 reads a new identifier from the sign-in ticket with a dictionary lookup that throws when the identifier is missing. The cookie-digest fallback described in the Design region and in Results is therefore never reached.
- M11 (suggestion): the template smoke run was recorded before the fix pass changed shipped source and tests, and it was not run again.
- M12 (nit): the browser module's Purpose region still describes capture cookies, which no longer exist.

I ran one targeted command, for M10. A throwaway runfile in a temporary folder serialized and deserialized a sign-in ticket without the identifier, then ran the same lookup expression. It threw KeyNotFoundException. I deleted the folder afterwards. I ran no build, test suite, audit or hooks, and I relied on the recorded results for those. I did not reproduce M10 in a browser.

I opened all four screenshots. The pages read well: the column gap and heading sizes are corrected, the HTML preview renders formatted content, and the phone layout fits. The goal restatement still matches the task, so I recorded no misread. I changed no product or kitchen files.

## Reviewer detail

fix pass needed for open findings M10, M11, M12
