# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e5db835a6e125923116a5d9502d6b68d0ff5af38..12db463cfbf5b30a6cca00e89696385ce7169aa8
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 6 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail/email-message.cs:79

Violation. The List-Unsubscribe-Post header is sent with the value "One-Click". RFC 8058 section 3.1 says the header MUST contain the key/value pair "List-Unsubscribe=One-Click", and RFC 726 Decision 4 gives the same value. Trigger (produced): every Announcement or Lifecycle message sent through the application endpoint. Impact: mailbox providers do not recognise the header, so one-click is not offered. A receiver that posts the header value as the body sends "One-Click", which our own endpoint rejects with 400. The test at source/container-apps/web/platform/mail/non-transactional-send-guard-tests.cs:188 asserts the wrong value, so it hides the defect. Fix: set the value to "List-Unsubscribe=One-Click" and correct the assertion. Recurrence: a test that posts the emitted header value verbatim to the endpoint and expects 200.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/platform/mail/mail-endpoints-server.cs:33

Violation. POST /Mail/Unsubscribe, GET /mail/status and POST /mail/status are mapped outside FastEndpoints but are not listed in WebServerOpenApiExcludedRoutes. That file's Design region requires every such route to be listed. Trigger (produced): the existing integration test. I ran one targeted command to check this suspected bug: `./bin/dev test --project web-server-integration-tests --filter-method Every_Served_Route_Should_Be_An_Operation_Or_Listed`. It failed and named exactly these three routes. Impact: the web-server integration suite is red, and the OpenAPI document omits served routes. The recorded Results ran only the two new mail test files, so they do not show this. Fix: add a row for each hand-mapped route that remains after M6, using the same path constant as the Map call. Record a run of the affected web-server and web-spa integration projects in Results. Recurrence: the existing test already guards this.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/platform/mail/mail-endpoints-server.cs:43

Violation. The one-click endpoint returns 400 for any content type except application/x-www-form-urlencoded. RFC 8058 section 3.2 says the POST content SHOULD be sent as multipart/form-data and MAY be sent as application/x-www-form-urlencoded. Trigger (produced): a mailbox provider that uses the recommended encoding. Impact: the recipient's unsubscribe is refused and they keep getting mail. The 726 resolution names only the urlencoded form; accepting both still satisfies it. Fix: delete the content-type comparison and keep HasFormContentType plus the form value check, since ReadFormAsync reads both encodings. Recurrence: add a multipart POST case to one-click-tests.cs.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/mail/pages/UnsubscribePage.razor:12

Violation. A person who presses Unsubscribe on the confirmation page lands on a blank page. The plain form posts to the same URL as the mailbox one-click POST, and that handler returns an empty 200 (mail-endpoints-server.cs:60). Opening the page with a missing or damaged token still shows a live button, which then gives a blank 400. evidence/mail-unsubscribe.png shows the page opened without a token and stops before the result. Trigger (produced): anyone who follows the visible link in an email and confirms. Impact: they cannot tell whether the opt-out worked. Fix: keep the empty 200 for the mailbox POST, and give the human form its own path or distinguishing field so it ends on a visible "You are unsubscribed" or "This link is not valid" state. Use plain copy for recipients instead of "lifecycle email" and "transactional messages", for example account and security messages. Recurrence: a test of the human form result for a valid and an invalid token, plus a screenshot of the success state.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/platform/postgres/ef-mail-preferences-infrastructure.cs:7

Violation: missing required coverage. No test references EfMailPreferences or the store replacement in PostgresDbModule (postgres-db-module-server.cs:104). The one-click test boots the web host without a PostgreSQL connection, so it uses the in-memory store. The recorded manual Development send does not read either store. Trigger (produced): any fault in the raw SQL insert, the shared-type query, address normalisation, the opt_out split, or the registration order. Impact: the store that Unrestricted delivery relies on as its pre-send authority is unproven. Fix: add an EF test in web-infrastructure-tests against a migrated database, following ef-payment-state-tests.cs. Cover a repeat write, case and whitespace normalisation, and suppression and opt-out staying independent for one address. Add a registration test following payment-state-registration-tests.cs: with a connection string both stores report IsDurable and the key ring is durable; without one both stay in memory and Unrestricted validation throws. Exclude both files from the template when postgres is off, as the existing ones are. Recurrence: those tests.

### M6 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/mail/pages/MailPage.razor:18

Violation. MailPage creates an HttpClient and calls GetFromJsonAsync in OnInitializedAsync, then posts a raw HTML form to a hand-mapped endpoint. The Design region of component-side-effect-analyzer.cs (TWA0026) says a component only dispatches actions and names HttpClientJsonExtensions.GetFromJsonAsync as covered. 726 Decision 6 calls /Admin/Mail a host contract and a page, but MailAdminSummary is declared in web-spa and there is no contract. I ran one targeted command to check whether the rule fires: a `dotnet build` of web-spa.csproj alone with --no-incremental --no-dependencies. It passed without reporting TWA0026, so the analyzer misses this call. Trigger (produced): every load and test send on the page. Impact: the read and the test send are invisible to state, the command palette, the action catalog and headless tests, and the page carries its own antiforgery handling. Fix: add a generated query contract for the mail status and a command contract for the test send, both under AdminAccess, and dispatch them from TimeWarp.State actions as DirectorySyncPage does. Delete the /mail/status routes and the antiforgery fields. Recurrence: add a TWA0026 analyzer test for HttpClient.GetFromJsonAsync<T> and fix the gap it shows.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/mail/pages/MailPage.razor:52

Opportunity. evidence/admin-mail.png shows a page that does not match the other admin pages. It uses a browser-default text box and button, as does the Unsubscribe page; the other admin pages use FluentTextInput and FluentButton. The settings use the browser's default indented definition list. The last send prints as 2027-01-01T13:27:29.7988923+00:00, while DirectorySyncPage uses a seconds-precision UTC format. "From address: Missing" reads as a fault even though the Development sender ignores that setting. Trigger (produced): every visit to either page. Impact: the pages look unfinished and the status is hard to read. Fix: use the Fluent controls, align labels and values in a compact layout with scoped CSS, format the time like the run history on DirectorySyncPage, and say the From address is not used by the Development sender. Return the last send as a timestamp plus an outcome, not one preformatted string. Recurrence: refresh both screenshots after the change.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail/live-email-sender.cs:86

Opportunity. The fence writes a .txt file with only To, Subject and the text body. It silently drops the HTML body, attachments, Reply-To, threading fields and custom headers. DevelopmentEmailSender.FormatPickup already writes a complete .eml. Trigger (produced): any fenced message that has an HTML body or an attachment. Impact: an operator inspecting the sink on a staging host cannot see what the recipient would have received, and the library now has two message writers. Fix: move FormatPickup into a shared internal writer and use it for both the pickup and the fence, keeping the original To. Recurrence: extend the fence test with an HTML body and an attachment and assert both appear in the file.

### M9 — Severity: nit — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail/mail-options.cs:9

Opportunity. The Design region still says any Sender other than Development means no provider is configured. That is no longer true: another id now selects a keyed ILiveEmailTransport. The region and the Purpose line also say nothing about Delivery, FenceDirectory, AllowedDomains or AllowedAddresses. Trigger (produced): an operator or agent reading this file to configure a live sender. Impact: the file that defines the settings gives wrong guidance and omits that a missing Delivery value is fenced. Fix: correct the sentence, and state that only the exact value Unrestricted removes the fence, that FenceDirectory is required for a fenced live sender, and that it must differ from PickupDirectory. Recurrence: none needed beyond keeping the region with the type.

## Evidence

- admin-mail.png
- mail-unsubscribe.png

## Reviewer summary

Round 1 review of task 726-002 at 12db463cf. The change is not ready: there are 9 open findings (6 bugs, 2 suggestions, 1 nit).

The sending rules follow the RFC resolution. That covers the recipient fence, allowlist matching, the order of suppression and opt-out checks, the unsubscribe guard, the feedback quota, and the startup check that runs after the database module.

What blocks it:
- M1: the one-click header is sent with the wrong value, and the unit test asserts that wrong value. Mail clients will not offer one-click unsubscribe.
- M2: the three new mail routes are not in the excluded-routes list, so an existing web-server integration test fails.
- M3: the unsubscribe endpoint rejects multipart/form-data, the encoding RFC 8058 recommends.
- M4: a person who presses Unsubscribe gets a blank page.
- M5: the PostgreSQL mail store and its registration have no test.
- M6: the admin page calls a hand-written JSON endpoint directly, not through a contract and a state action.

Commands I ran:
- `./bin/dev test --project web-server-integration-tests --filter-method Every_Served_Route_Should_Be_An_Operation_Or_Listed`, for M2: failed, naming all three mail routes.
- `dotnet build` of web-spa.csproj only (--no-incremental --no-dependencies), for M6: passed without reporting TWA0026, so the analyzer misses this call.
- `./bin/dev test --project web-spa-integration-tests --filter-class All_Should_`, to check the page registry after the new pages: passed.
I also read the published RFC 8058 text for M1 and M3. I did not run a full build, full test run or audit.

The recorded Results list only the two new mail test files, the build and the template smoke, so M2 was not caught. The implementer's goal restatement matches the task, so I recorded no misread. I changed no product or kitchen files. The branch was 30 commits behind master at review time; I saw no newer migrations on master, but I did not review the merge.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7, M8, M9
