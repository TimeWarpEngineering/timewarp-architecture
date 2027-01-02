# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 88add639a76c659131c57e20f321d2f62dfa543e..e2c1fa424526d187e5031e92eceb926ccc977472
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:234

Violation in round 1: the WebServer -> MailInbound reference was refused by the package model. Fixed in round 2: the edge is in AllowedEdges with a stated basis, and Results records the conformance classes passing with zero refused edges. Not touched by this delta.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/developer/pages/MailExplorerPage.razor.css:5

Violation in round 1: .columns used an undefined spacing token, so the gap was 0. Fixed in round 2 with --twe-space-3. Both desktop screenshots opened this round show the gap.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-capture.cs:61

Violation in round 1: sends made from a server circuit were not captured. Fixed in round 2: the key is the principal plus a per-sign-in identifier in the forwarded identity ticket. The integration test now covers this for both new and older tickets.

### M4 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/mail/mail-explorer-tests.cs:16

Violation in round 1: clear, isolation and production exclusion had no real tests. Fixed in round 2 with host-level tests. This delta moves the scenario into a shared method and keeps every assertion.

### M5 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/developer/pages/MailExplorerPage.razor:85

Opportunity in round 1: the HTML preview did not render ordinary HTML mail. Fixed in round 2 with a fully sandboxed iframe and a default-src 'none' content policy. Not touched by this delta.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-capture.cs:89

Opportunity in round 1: the mail test route was a copied literal. Fixed in round 2: the check uses SendTestMail.Command.RouteTemplate.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-contracts/mail-explorer.cs:12

Opportunity in round 1: the action was a free string and a repeated Start gave a validation error. Fixed in round 2 with a closed Operation enum, a 400 for undefined values, and Start returning the current snapshot.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-session.cs:21

Opportunity in round 1: one static lock covered every session. Fixed in round 2: each session serializes its own changes through its own bounded channel.

### M9 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/developer/pages/MailExplorerPage.razor.css:16

Opportunity in round 1: message subjects rendered about as large as the page title. Fixed in round 2 with the section-title type token. mail-explorer-page.png shows a clear hierarchy.

### M10 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-capture.cs:76

Violation in round 2: the dictionary indexer threw for a sign-in ticket without the identifier, so the cookie-digest fallback was unreachable and older sign-ins got a server error. Fixed: the code uses Properties.GetString, which returns null for a missing key, so the fallback runs as the Design region says. Capture_Should_Work_With_Tickets_Issued_Before_Mail_Explorer removes the identifier during a real sign-in, asserts it was present, and runs the whole capture, isolation and clear scenario. Results records all five tests passing.

### M11 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/752-add-a-development-mail-explorer-for-captured-messages-and-simulated-replies/work.md

Opportunity in round 2: the recorded template smoke predated the fix pass. Fixed: 'Round 2 fixes and validation' records ./bin/dev template-smoke passing after the ticket fix. SmokeDefault built, the generated suites passed 737/737 web, 14/14 API and 19/19 shared, and SmokeNoPostgres built.

### M12 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/source/features/mail-explorer.ts:2

Opportunity in round 2: the Purpose region described a capture cookie that no longer exists. Fixed: it now says the same-origin browser request carries the sign-in cookie and fetch metadata to the server in both render modes.

## Reviewer notes

Reviewed the round 2 fix pass, 88add639a..e2c1fa424: one line in mail-capture.cs, one Purpose line in mail-explorer.ts, the integration test and its global using, plus the updated Results and the new screenshot. GetString returns null for a missing identifier, so older tickets reach the cookie digest. The server circuit forwards the same sign-in cookie, so the digest matches between the browser request and the circuit's send. The new test goes through real passkey registration, and its ShouldBeTrue on the removal would fail if the option hooks ran in the wrong order, so it does exercise the older-ticket path. The shared scenario method keeps every earlier assertion, so nothing was weakened. The recorded gates cover the delta, including template smoke after the fix. The two screenshots opened this round read well as product pages. The goal restatement matches the task. No new findings, and M1 to M12 are all fixed.
