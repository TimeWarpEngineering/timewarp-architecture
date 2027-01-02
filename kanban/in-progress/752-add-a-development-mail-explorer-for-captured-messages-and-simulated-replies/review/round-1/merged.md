# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d3ecc4f09a0b4d9e8348ecdde344aac9ed3c7d0f..c5dc00198b04247a7c5015818b331e8bed88a676
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 4 | 0 | 0 |
| suggestion | 4 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/web-server.csproj:37

Violation. The new web-server -> timewarp-mail-inbound reference is refused by the repository's package model. Trigger (produced): tests/architecture/architecture-conformance-tests Check_Should_FindNoRefusedEdge, which is in the CI fast group. architecture-package-model.cs is an allow-list and has WebServer -> Mail but no WebServer -> MailInbound. Impact: ci (fast) fails; the recorded gates ran only mail-explorer-tests and platform-pin-rules-tests, so this was missed. Targeted check and reason: I ran the already compiled test with --filter-method Check_Should_FindNoRefusedEdge to confirm this one edge. Runs against the real solution and a cut-down solution with the real web-server project timed out, so I used temporary stub projects with the same assembly names. Result: 'WebServer -> MailInbound refused by PK010'; the control edge WebServer -> Mail had 0 refusals. Fix: add new("WebServer", "MailInbound", <basis>) to AllowedEdges with a basis that states the decision (the Development Mail Explorer runs an isolated in-memory inbox; the optional Resend adapter stays unreferenced), then run the architecture-conformance-tests project and record it in Results. Recurrence: the existing conformance test.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/developer/pages/MailExplorerPage.razor.css:5

Violation. .columns uses gap: var(--twe-space-4), but tokens.css defines only --twe-space-1, 2, 3, 6 and 12, so the declaration is invalid and the gap is 0. Trigger (produced): open the page with any message. Impact: the message list and the conversation card touch edge to edge, visible in mail-explorer-page.png and developer-mail-explorer.png; on a phone the stacked list and conversation also get no gap. Fix: use --twe-space-3 or --twe-space-6 and retake the desktop screenshots. Recurrence: a build or dev-cli check that every var(--twe-*) used in a .razor.css file is defined in tokens.css (proposed).

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-capture.cs:46

Violation. Sends made while the app is on a server circuit are silently not captured. Found by reading the code; not reproduced in a browser. Trigger (produced): the default InteractiveAuto mode on a load where WebAssembly is not cached yet. Start capture, go to Admin -> Mail and send a test. The send is a server-side HttpClient self-call. IdentitySessionCookieForwardingHandler copies cookies from the circuit's original request, which predates the __Host-MailExplorer cookie that the browser fetch just set, so CaptureAsync returns at its first check. The session key also includes Request.Host, and the self-call uses the service-discovery host (the public one is only in X-Forwarded-Host), so the lookup can miss even when the cookie is present. Feedback sends use the same path. Impact: the page promises messages 'you trigger in this browser', but the Outbox stays empty with no explanation. Fix: key the capture session on something the forwarded request already carries, such as the authenticated identity session, and drop Request.Host from the key or resolve the public host through the existing forwarded-origin accessor. Alternatively send these requests from the browser. Recurrence: an integration test that sends the mail test through the server-side named client after capture has started.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/mail/mail-explorer-tests.cs:12

Violation. Checklist item 5 requires verification of clear, isolation and production exclusion, and the record does not cover it. Production_And_Anonymous_Requests_Should_Have_No_Capture only checks DI registration and OwnerAsync on an empty context. The isolation assertions create two separate MailSession objects, which cannot share data, so they never exercise the MailCapture key. No test covers the 404 middleware in program.cs, the Production absence of the POST endpoint, a signed-in non-administrator, one administrator presenting another's capture cookie, a missing or cross-site Sec-Fetch-Site, an X-Organization-Id request from a real administrator, or clear. The browser steps cover only anonymous access and clear. Impact: the access and privacy guarantees can regress unnoticed. Fix: add host-level tests through MailCapture.ExecuteAsync and the pipeline for those cases, including a Production environment host, and list them in Results. Recurrence: those tests.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-session.cs:24

Opportunity. The HTML preview is safe but does not preview ordinary HTML mail. Preview encodes everything and restores only bare p, b, strong, em, i, br, ul and li tags. Trigger: an HtmlBody with an attribute, link, heading, table, <br /> or entity, such as <p style=...> or &amp;. Impact: the reader sees literal markup and double-encoded entities, and unbalanced restored tags go into the page as a MarkupString. No sender in the template sets HtmlBody today, so the browser evidence never shows this view. Fix: return the original HTML and render it in an iframe with an empty sandbox attribute and a srcdoc whose Content-Security-Policy is default-src 'none'; style-src 'unsafe-inline'. That blocks scripts and remote loads without a hand-written tag filter, and the string replacement can be deleted. Recurrence: a browser test with a realistic HTML message containing a script and a remote image.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-capture.cs:53

Opportunity. CaptureAsync compares the path with the literal "/api/admin/mail/test", a copy of the route declared by [ApiRoute] on SendTestMail.Command. Trigger: that contract's route changes. Impact: admin mail tests stop being captured with no build error. The repo rule is that when two things must agree, one is generated from the other. Fix: compare with "/" + SendTestMail.Command.RouteTemplate, the generated constant other endpoints already use. Recurrence: the shared constant.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-contracts/mail-explorer.cs:15

Opportunity. Request.Action is a free string (start, read, clear, compose, reply, replay) compared in two server files and typed again in the page. Trigger (produced): two tabs both show 'Capture off'; start capture in one, then press Start capture in the other. The session exists, so "start" falls through to address validation. Impact: the user sees 'Enter a valid address and message.' after pressing Start; an unknown action gets the same message. Fix: make Action a closed enum and switch on it exhaustively, with start on an active session returning the current snapshot. Recurrence: the enum and an exhaustive switch.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/mail-explorer/mail-session.cs:20

Opportunity. SemaphoreSlim is static, so one lock covers every administrator's session although it only protects per-instance state (Messages, Notice, InboundInbox). Trigger: two administrators use the explorer, or send captured mail, at the same time. Impact: private sessions are coupled and every captured send waits on unrelated sessions. Fix: make it an instance field. If that raises the disposable-field analyzer, dispose the session from a cache post-eviction callback, or make the in-memory work synchronous under a Lock. Recurrence: per-session ownership of the lock.

### M9 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/developer/pages/MailExplorerPage.razor:69

Opportunity. Each message subject is an unstyled h3 and renders about as large as the page title. In mail-explorer-page.png the Feedback subject wraps over two lines and outweighs the 'Mail Explorer' heading; the phone screenshot shows the same size. Trigger: any selected message. Impact: weak visual hierarchy, and a thread of several messages is harder to scan. Fix: set the subject to font-size: var(--twe-text-section-title) with a semibold weight in MailExplorerPage.razor.css. Recurrence: none needed beyond using the existing type token.

## Evidence

- mail-explorer-page.png
- developer-mail-explorer.png
- mail-explorer-phone.png

## Reviewer summary

Reviewed task 752 at c5dc00198 (round 1, general axis): the full diff, the code it reaches, the recorded gates and all three screenshots. The simulator design is sound. Each session has its own in-memory inbox, the real 736 trust rules decide each reply, attachments show metadata only, replayed events add nothing, and the server requires Development plus an unscoped administrator. The implementer's goal restatement matches the task, so I recorded no misread.

A fix pass is needed. There are four bugs, four suggestions and one nit:
- M1: web-server now references TimeWarp.Mail.Inbound, but the package conformance model does not allow that edge. CI's fast group will fail, and the recorded gates did not run that test.
- M2: the two columns touch because the CSS uses a spacing token that does not exist. This is visible in both desktop screenshots.
- M3: while the page is still server-rendered, which is the default Auto mode's first load, an Admin mail test or Feedback send is silently not captured. I found this by reading the code and did not reproduce it in a browser.
- M4: production exclusion, owner isolation and clear have no automated test, and the recorded browser checks cover only clear and anonymous access.
- M5 to M9 cover the HTML preview, a copied route string, string-typed actions, a process-wide lock and heading size.

Checks I ran: no build, full test run or audit. For M1 only, I ran the already compiled conformance test (Check_Should_FindNoRefusedEdge). Runs against the real solution and against a cut-down solution containing the real web-server project hit my time limits without a result. I then ran it on temporary stub projects with the same assembly names. It reported 'WebServer -> MailInbound refused by PK010', and the already allowed WebServer -> Mail edge had 0 refusals. The stub runs also exit as failed because the test's accepted-path list does not match a stub solution, so the refusal counts are the evidence. I deleted my temporary folder and changed no product or kitchen files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7, M8, M9
