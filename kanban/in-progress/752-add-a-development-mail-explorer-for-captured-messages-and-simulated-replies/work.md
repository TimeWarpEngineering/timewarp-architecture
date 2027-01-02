## Session
- CI fix pass 4 (2027-01-02). Rechecked the goal and each item below against task.md for PR 964.
- Round 2 fixes for M10–M12 (2027-01-02). Rechecked the goal and all items below against task.md.
- Round 1 fixes for M1–M9 (2027-01-02). Goal and checklist below remain unchanged.

- Implementation: task 752 (2027-01-02)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-02T13:55:38Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d89f8c77-99e5-4d0f-aad1-17c8bfd7e9d2, max-turns 120, artifacts verdict.json — 2027-01-02T14:04:35Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T14:22:25Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T14:44:31Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-02T15:21:54Z

## Goal (implementer restatement)

Give a developer a browser-only mail demo in Developer → Mail Explorer. Today DevelopmentEmailSender logs a message and can write an .eml, yet an administrator who files feedback cannot see the result. Make it possible to inspect a real captured message, simulate a reply and follow the conversation without external delivery. Reuse TimeWarp.Mail and the 736 inbound work in C#. No required Mailpit container, SMTP service, external provider or new third-party dependency.
- Add a discoverable Development-only page with Inbox, Outbox, conversation view and a clear empty state. Let an authorized operator start a private capture session in the browser and inspect new mail without terminal commands. Show when capture is off and how to enable it safely. Keep captured content private to the authorized demo context. Bound retention and provide a Clear action to remove demo data.
- Capture actual Development sends through the existing sender, including Admin → Mail test and Feedback receipt, admin reply and notifying status change. Preserve log-only and pickup behavior when capture is off. Show sender, recipients, subject, time, message and thread headers, plain text, safe HTML preview, attachments and available outcome history. Do not infer delivery or manufacture missing events.
- Provide local Compose and Simulate reply actions. Demonstrate a correlated round trip using an issued reply address and the real inbox and trust rules. Show which reply belongs to which message, the observable disposition and why. Keep synthetic demo effects isolated. An unverified sender, invalid token or duplicate must not gain authority or repeat a business action. Clearly label simulations and distinguish them from provider traffic.
- Enforce Development and appropriate administrator/developer permissions on the server and navigation. Deny access in production and to unauthorized users, including direct requests and attachment access. Isolate data across users and tenants. Confine file access, block active HTML and remote loads, and prevent outbound delivery or forwarding from the simulator.
- Verify capture, clear, replay, threading, invalid and duplicate inputs, isolation, safe rendering and production exclusion. Exercise actual browser flows on desktop and phone. Include UI evidence, generated-app smoke results and a short click-by-click demo in work.md. Explain any limitations when PostgreSQL or optional adapters are absent.
Propagation: required
Build this independently of 750. Keep Setup changes and Admin Mail configuration/feedback wording with 751. Record the Explorer route and capture behavior for that task. Verify the shared template can serve TimeWarp Factory (timewarp-factory), CrunchIt and TimeWarp Financial without overwriting instance-specific Developer navigation or requiring additional services. Document upgrade steps and leave those repositories and deployments untouched.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7, M8, M9
- Round 2: Blocked — open M10, M11, M12
- Round 3: Done
## Notes

Task 751 can link to `/Developer/MailExplorer` under Developer. A real administrator browser session and the Development sender are required. Start capture first, trigger a send in that browser, then return and refresh. Capture reads no pickup directory. Clear removes the private in-memory capture and preserves sign-in, leaving any independently configured logs and pickup files alone.

The simulator uses a separate reply address per outbound row. It submits a synthetic authenticated transport event with passing alignment to a private 736 inbox. The sender has no verified mailbox ceremony, so even a matching address requires browser confirmation. There is no confirmation executor, named action, forwarder or provider adapter. Attachment names, media types and lengths are visible. The browser never receives file bytes or paths to open.

### Upgrade

For TimeWarp Factory, CrunchIt and TimeWarp Financial, update the shared platform packages together to the release containing this change, including TimeWarp.Mail.Inbound. Bring over the new contracts, capture service, SPA action, browser module, page and registration changes. Keep existing Developer entries, custom route order and instance settings. Add the page's own Nav attribute and merge the availability check into the existing navigation filter. Rebuild the SPA assets and test with a local Development profile. No changes to instance repos, deployments, SMTP or database schemas are required.

Without PostgreSQL the feedback feature is unavailable. Admin test, local compose and the isolated memory inbox need no PostgreSQL or inbound adapter. A server restart loses all sessions. Organization-scoped requests are excluded. Support is limited to the existing unscoped admin demo.

## Results

Added Developer → Mail Explorer for private Development mail tests and Feedback sends. The browser can inspect captured messages and simulate replies through a separate in-memory TimeWarp.Mail.Inbound inbox. The simulator shows the observed trust decision and duplicate handling without delivering mail or executing business actions. Capture is limited to 32 messages for 20 minutes per administrator browser session. Generated apps take the inbound package at the same platform version.

[Desktop round trip](evidence/developer-mail-explorer.png) · [Feedback Outbox](evidence/mail-explorer-feedback.png) · [Phone rejection](evidence/mail-explorer-phone.png) · [Sandboxed HTML fixture](evidence/mail-explorer-html.png) · [Fresh capture](evidence/mail-explorer.png) · [Evidence index](evidence/readme.md)

### How to validate

1. Smoke — Start a local Development app with the Development sender. Create the first administrator with a passkey. Choose Developer → Mail Explorer → Start capture.
   Expect — Empty Outbox and Inbox. A separate anonymous browser requesting the route or session must go to sign-in.
2. Smoke — Choose Admin → Mail, enter alex@example.org, click Send test, then return to Mail Explorer. Expand Thread headers and attachments.
   Expect — One accepted test with the sender's Message-ID, plain text and no claim about delivery.
3. Smoke — Enter a message under Simulate reply, submit it and click Replay event.
   Expect — A single reply under the original with BrowserConfirmation for the unverified address. Replay reports a duplicate and adds no row.
4. Smoke — At phone width choose Compose, enter a recipient, subject and message, then Add to Outbox. Select Use invalid reply token and simulate a reply. Clear and start capture again.
   Expect — Rejected, followed by an empty new session. The 390 × 844 layout had no horizontal overflow.
5. Smoke — With PostgreSQL, save a profile email, then file Feedback with Email me a copy. In Feedback review send a reply, change status to UnderReview and then Planned. Reopen the Explorer.
   Expect — Exactly three messages. The receipt, reply and Planned notification appeared. UnderReview sent nothing.

### Review disposition

- Clean after three rounds (effort 2, general reviewer). All 12 findings are fixed: 5 bugs, 5 suggestions and 2 nits. None open, none wontfix.
- Round 3 reviewed the M10–M12 fix pass at e2c1fa424 and raised nothing new. The goal restatement matches the task.
- Records: `review/review-framework.md` and `review/round-1/` to `review/round-3/` (`merged.md` and `verdict.json` in each).

### Gate record

- `./bin/dev check-version` passed with 2.0.0-beta.56 ahead of beta.55.
- `./bin/dev build` passed with 0 errors and 0 warnings after fixing analyzer findings.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/mail/mail-explorer-tests.cs tests/tools/dev-cli-tests/platform-pin-rules-tests.cs` passed in one invocation.
  - `tests/container-apps/web/web-server-integration-tests/features/mail/mail-explorer-tests.cs` passed (project test, no standalone guard).
  - `tests/tools/dev-cli-tests/platform-pin-rules-tests.cs` passed (project test, no standalone guard).
- `./bin/dev run` and Playwright CLI passed the five browser checks above with a virtual passkey, isolated Aspire ports and disposable local PostgreSQL. The browser accepted the local development certificate for this test. Restored the launch profile after startup.
- `./bin/dev template-smoke` passed SmokeDefault including the generated CLI, migrations and Jaribu checks, and built SmokeNoPostgres. The 13 platform pins include TimeWarp.Mail.Inbound. The generated Developer folder retains ClaimsPage alongside MailExplorerPage. Compatibility was checked on the shared template, without modifying or running downstream applications.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 5 warnings (build settings, gitignore scope, unresolved latest Mail and Mail.Inbound versions, workflow settings and unmatched written paths).

### Round 1 fixes and validation

- M1, M6 — The architecture model permits the web host to use the isolated MailInbound inbox. The Resend adapter remains optional. The capture check uses the generated mail test route.
- M3, M4 — Capture follows the administrator and their Development sign-in through the server circuit. A separate capture cookie no longer exists. Older tickets use a cookie digest until the next sign-in, so renewal of an older ticket can end capture. Sign in again to use the stable identifier.
- M7, M8 — A shared operation enum rejects unknown values. Repeating Start reads the existing session. Each session serializes its own changes through a bounded channel.
- M2, M5, M9 — Smoke with Playwright CLI on the Development app. Expect a 12px gap, 18px semibold subjects and no horizontal overflow at 390px. All passed. For the preview, intercept one session response and supply a styled heading with an entity, table, line break, title-changing script and remote image in the first message's HTML. Expect formatted text, an unchanged frame title and zero image requests. All passed. The template sends plain text, so the HTML screenshot uses this fixture.
- `./bin/dev build` passed with zero errors and warnings after analyzer and enum serialization fixes.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/mail/mail-explorer-tests.cs tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs` selected both project files together. Neither has a standalone runfile guard.
  - `tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs` passed both classes against the real solution with zero refused edges, 912 unclaimed names and six unlisted projects reported as warnings.
  - `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/mail/mail-explorer-tests.cs` passed all four on retry after the first run found numeric operations rejected by the server. The browser now sends enum names. Covered the real named client, repeated Start, two administrators, member and anonymous denial, missing and cross-site fetch metadata, organization header, unknown operation, Clear, Production page 404 and absent POST registration.
- `./bin/dev run` with disposable PostgreSQL and Playwright CLI passed the Admin mail round trip, duplicate replay, phone invalid token, Clear and all three expected Feedback sends. Restored the launch settings and stopped the app.
- `ganda repo audit --fix` passed with 48 checks passed, zero failures and six warnings. The report notes build and workflow settings, gitignore scope, unresolved Mail package versions, unmatched paths and the live task 750 kitchen.

### Round 2 fixes and validation

- M10 — Read the optional sign-in identifier with GetString. A missing identifier now reaches the cookie digest fallback. Renewal can still end capture for an older ticket.
- M12 — Corrected the browser module's Purpose to describe same-origin requests with the sign-in cookie and fetch metadata in both render modes.
- `./bin/dev build` passed with zero errors and warnings after moving the cookie authentication import to the test project's global imports (TW0007).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/mail/mail-explorer-tests.cs` passed all five tests (project file without a standalone guard). Smoke — remove the identifier at test sign-in and repeat the server circuit scenario. Expect Start, capture, administrator isolation and Clear to work with both ticket formats.
- `./bin/dev run` and Playwright CLI passed with isolated Aspire ports, disposable PostgreSQL and a virtual passkey. Smoke — open Developer → Mail Explorer, start capture and refresh. Expect private capture at 0/32 and empty Inbox and Outbox. Restored the launch profile and stopped the app.
- M11 — `./bin/dev template-smoke` passed after the ticket fix. SmokeDefault built, the generated CLI build passed, standalone files passed 6/6, 5/5 and 4/4, and the generated Jaribu suites passed 737/737 web, 14/14 API and 19/19 shared. SmokeNoPostgres built successfully.
- `ganda repo audit --fix` passed with 49 checks passed, zero failures and five warnings covering build settings, gitignore scope, unresolved latest Mail and Mail.Inbound releases, workflow settings and 40 unmatched paths.

### CI fix pass 4

[Integration run 53312861294](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/53312861294/job/165108129690) failed four assertions. Replaced the folder and message buttons with FluentButton. The palette and navigation tests now expect the Development-only page to be absent without the Development handler. The server lists the browser session POST in its OpenAPI exclusions only in Development.

- `./bin/dev build` passed with zero warnings and errors after correcting the TWA0023 lambda parameter name.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/{command-palette,navigation-destinations,razor-raw-button-guard}-tests.cs tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` passed in one invocation. All four are project tests without a standalone runfile guard.
  - `command-palette-tests.cs` passed.
  - `navigation-destinations-tests.cs` passed.
  - `razor-raw-button-guard-tests.cs` passed.
  - `open-api-served-route-coverage-tests.cs` passed.
- Smoke — Run `./bin/dev run` with disposable PostgreSQL, create a local administrator passkey, start capture, compose locally, switch to Inbox, return to Outbox and select the message. Expect an empty Inbox and a highlighted Outbox and message with the correct conversation. Playwright CLI passed on desktop and verified no horizontal overflow at 390 px. [Updated controls](evidence/mail-explorer-page.png). Restored the launch profile and stopped the app.
- `ganda repo audit --fix` passed with 49 checks passed, zero failures and five warnings (build settings, gitignore scope, package pin currency, workflow settings and written paths).
