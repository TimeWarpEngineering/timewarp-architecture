## Session

Task 726-003, implementer-codex, claimed task branch.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-01T15:44:57Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 72725753-31d3-47da-974f-8965a4753759, max-turns 120, artifacts verdict.json — 2027-01-01T15:48:37Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-01T16:15:34Z

## Goal (implementer restatement)

Add `TimeWarp.Mail.Resend` and `TimeWarp.Mail.Smtp` as packable libraries the template host does not reference. Resend is the reference HTTP adapter. SMTP is the MIME proof and is not an unrestricted sender. The binding resolution is Decision 1 and Decision 5 of task 726. Locate `rfc/rfc.md` with `find kanban -type f -path '*/726-rfc-production-email/rfc/rfc.md'` (exactly one match).
Postmark, Amazon SES, Mailgun, Azure Communication Services, and Microsoft 365 Graph `sendMail` are not this task. Graph, if a later task adds it, is the only package that may reference Graph or Entra.
- `TimeWarp.Mail.Resend` sends with a typed `HttpClient` to `POST /emails` (or batch). No vendor SDK. It does not call Resend Broadcasts
- One `Idempotency-Key` per logical send, frozen body, kept by Resend for 24 hours. Retry a timeout or a 5xx only with that key. Do not retry `409 invalid_idempotent_request`. A later retry is allowed for `409 concurrent_idempotent_requests`. `429` backs off and is not treated as a 5xx
- The named client may keep the standard resilience handler's timeout and circuit breaker. It must not add a POST retry beside the idempotent one. `DisableForUnsafeHttpMethods` already skips POST on the app-wide handler; do not describe this client as free of `ConfigureHttpClientDefaults` unless the registration removes those handlers
- Verify Resend webhooks from the raw body with `svix-id`, `svix-timestamp`, and `svix-signature`, then call the suppression and opt-out ports. The core library does not verify Svix
- `TimeWarp.Mail.Smtp` uses MailKit inside that package only. One attempt, no idempotency key. The SMTP module refuses `Mail:Delivery` `Unrestricted` until a bounce intake is registered. This task does not add that intake
- A transport that cannot preserve `In-Reply-To`, `References`, or a custom header the caller set fails the send. It does not drop the header
- `FromAddress` and `FromDisplayName` reject CR and LF. Credentials are configuration or `IProtectedSecretStore` names. `MailOptions` grows no Resend or SMTP fields; those sections live in the adapter assemblies
- Neither package is a `ProjectReference` of `web-server`, `web-application`, or `web-spa`. Adding one is a reference plus a module registration that replaces `IEmailSender` after `MailModule`
- The development sender and `SmokeNoPostgres` still build with neither package referenced
A live adapter without the fence can mail the world. This task starts after the fence and the durable-store startup check exist.

## Integration notes

- Reference the chosen adapter and call `ResendModule.ConfigureServices` or `SmtpModule.ConfigureServices` after `MailModule.ConfigureServices`. Set `Mail:Sender` to `Resend` or `Smtp` respectively. The keyed registration makes the existing scoped sender factory select `LiveEmailSender`, keeping the fence, feedback limits, durable-store check and category policy intact. Both adapters rely on the application unsubscribe endpoint.
- Set `Mail:FromAddress` and optionally `Mail:FromDisplayName`. The existing core setters reject line breaks. Supply `Resend:ApiKey` and `Resend:WebhookSecret` through configuration. A receiving host passes the unparsed body and the three Svix header values to scoped `ResendWebhook.HandleAsync`. Reject false, acknowledge true and allow failed store writes to trigger provider redelivery.
- Resend makes at most one replay. A 429 honors Retry-After up to one minute and defaults to one second. Longer waits and all conflicts surface to the caller. The typed client retains the host's standard resilience pipeline.
- [Resend's threading guide](https://resend.com/changelog/message-id-for-sent-emails) identifies the wire value as `message_id` on the retrieved email. The adapter refuses an explicit Message-ID before sending because preservation is undocumented. Each accepted POST with a resource UUID gets a separate GET. If the key cannot read email or metadata is unavailable, the result remains accepted with a null MessageId. No resend follows a failed lookup.
- SMTP uses `Smtp:Host` and `Smtp:Port` (default 587), with optional `Smtp:Username` and `Smtp:Password`. It requires TLS on connect for 465 and STARTTLS otherwise. The SMTP selection rejects unrestricted delivery when the host resolves mail options at startup. No bounce intake ships here.
- Checked the restored libraries in web-server, web-application and web-spa project.assets.json. All three exclude the adapter libraries, MimeKit and MailKit. No live provider credentials or deliveries were used.

## Results

Added optional Resend and SMTP packages behind the existing live mail policy. Resend sends a frozen, keyed HTTP request and verifies signed webhook bytes before recording complaints, permanent bounces or opt-outs. SMTP sends one MIME message over TLS and refuses unrestricted delivery without bounce intake. The template host and generated applications retain the development sender without either adapter. The release guard checks 15 packages, architecture conformance enforces host isolation, and the fast CI group runs the adapter suite. Resend retrieves the provider’s wire Message-ID for threading.

### Review disposition

- Two rounds, effort 2, roster `general`. Outcome: accepted-exceptions, 0 open.
- Fixed: 3 bugs (M1, M2, M3) and 2 suggestions (M4, M5). Wontfix: 1 nit (M6, constructed trigger: two HttpClient timeouts in a host without the standard resilience handler).
- The reviewer could not open the cited Resend page (web access denied). The `message_id` lookup has not been checked against the live API. If the field is missing, the send stays accepted with a null MessageId.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

### How to validate

- Smoke with `./bin/dev build`. Passed with zero warnings and zero errors after correcting naming and namespace diagnostics. The standalone entry point was then adjusted for runfile compilation and the project rebuilt by its test gate.
- `./bin/dev test tests/libraries/mail-adapters/mail-adapter-tests.cs` passed 6/6. Expect identical replay bytes and keys, rate-limit delay, no conflict replay, provider ID lookup without replay, explicit ID rejection, authenticated preference updates, MIME round-trip, rejection of hidden headers and the SMTP startup refusal.
- `./bin/dev test --project mail-adapter-tests` passed in the fast group. Expect the same suite through Microsoft.Testing.Platform. The new global-usings.cs is an import file.
- `./bin/dev test --project architecture-conformance-tests` passed. The project model in architecture-package-model.cs permits both adapters to depend on Mail and forbids six host edges.
- `./bin/dev test --project dev-cli-tests` passed 639/639. The following project files have no standalone runfile guard.
  - release-packages-tests.cs verifies both additional packages at the shared version.
  - test-groups-tests.cs verifies MSBuild compiles the runfiles outside the manual startup sandbox.
  - analyzer-exception-inventory-tests.cs verifies the smoke inventory matches unconditional template exclusions.
- `./bin/dev check-version` passed for 2.0.0-beta.56 including both adapters.
- `./bin/dev template-smoke` passed. Expect SmokeDefault and SmokeNoPostgres to build with neither adapter installed.
- `dotnet pack <adapter.csproj> -c Release --no-build -o artifacts/mail-pack` passed for both projects. Inspected both manifests and confirmed only SMTP depends on MailKit.
- `ganda repo audit --fix` passed 49 checks with zero failures and five warnings (build settings, gitignore scope, unresolved latest TimeWarp.Mail release, workflow settings and written paths).

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Done
## Fix pass notes

Round 1 covers the release inventory, architecture edges, CI test discovery, Resend wire identity and template exclusions. The goal and checklist above still apply.
