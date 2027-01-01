# RFC: Production email

**Status:** decisions resolved 2026-12-31 and folded into Design regions plus child kitchens on this task. This file stays the debate record. The resolution section below is the outcome; the option text above it is what the reviewers voted on.

**Host:** task 726. Locate this file with `find kanban -type f -path '*/726-rfc-production-email/rfc/rfc.md'` (exactly one match). The column is not part of the reference.
**Date:** 2026-12-31
**Routine:** `tw-rfc-ballot`

## Why this exists

Generated apps send mail through a development pickup file. The day they deploy, that seam cannot carry HTML, attachments, threading headers, a real transport, a fence that stops staging from mailing the world, or bounce and unsubscribe state. Feedback is the only caller today. Later work (inbound reply, task 736; agent-to-agent envelopes, task 739; durable waves, task 728) needs the outbound contract to be stable before those tasks start.

This RFC decides the contract, the provider seam, the fence, suppression, durability, and packaging. It does not implement the adapters.

## Out of scope

- SMS, push, chat, Slack, voice.
- Inbound parsing and helpdesk ticketing (task 736 consumes the headers this RFC reserves; it does not define them).
- Visual drip-campaign builders.
- Choosing a job runner. Task 728 owns durable execution. This RFC only names the port a wave hands work to.

## Evidence matrix

Verified in this worktree on 2026-12-31. Reviewers re-check any row they rely on.

| Claim | Path | What is there |
| --- | --- | --- |
| Plain-text message, one recipient, no from-address | `source/container-apps/web/platform/mail/email-message-application.cs` | Constructor `(to, subject, body)`. Rejects CR/LF in `to` and `subject` only. Body may contain line breaks. Design says a provider owns the from-address outside this type. |
| Send port returns no result | `source/container-apps/web/platform/mail/i-email-sender-application.cs` | `Task SendAsync(EmailMessage, CancellationToken)`. Design: a send may throw; committed callers treat mail as best-effort. No provider SDK. |
| Selector is one string | `source/container-apps/web/platform/mail/mail-options-server.cs` | Section `Mail`. `Sender`, `PickupDirectory`, `PublicBaseUrl` (`Uri`). Design: no credentials. |
| Two registrations | `source/container-apps/web/platform/mail/mail-module-server.cs` | `Sender == "Development"` → `DevelopmentEmailSender`. Anything else → `UnconfiguredEmailSender`. |
| Pickup sender | `source/container-apps/web/platform/mail/development-email-sender-server.cs` | No network. Information log is recipient and subject (`[PersonalData]` on To). Body is Debug (`[SensitiveData]`). Non-empty pickup directory gets one `.eml` with fixed `From: no-reply@localhost`. |
| Unconfigured sender throws | `source/container-apps/web/platform/mail/unconfigured-email-sender-server.cs` | `InvalidOperationException("No mail provider is configured")`. |
| Development config | `source/container-apps/web/projects/web-server/appsettings.Development.json` | `Mail:Sender` = `Development`, `Mail:PickupDirectory` = `""` (log only). |
| Mail is not behind postgres | `source/container-apps/web/projects/web-server/program.cs` | `FeedbackModule` is inside `#if postgres` (lines 212–214). `MailModule` is outside it (line 215). |
| Feedback callers | `source/container-apps/web/features/feedback/submit-feedback/submit-feedback-handler-application.cs` (`TrySendCopyAsync`); `source/container-apps/web/features/feedback/feedback-filer-mail-application.cs` (`SendReplyAsync`, `SendStatusChangeAsync`) | All construct `new EmailMessage(email, subject, body)`. Reply and status use `CancellationToken.None` after the store write. Failures other than cancellation become "not sent"; the write stays. |
| Header tests | `source/container-apps/web/features/feedback/feedback-filing-tests.cs` | `EmailMessage_Should_RejectLineBreaksInHeaders` covers CR/LF in to and subject, and allows a line break in the body. |
| Live-provider gate already decided | `kanban/done/273-add-user-feedback-filings-with-an-id-permalink-and-optional-email-copy/task.md` | A real provider needs a verified profile email or a send rate limit before "email me a copy" goes live. `Profile.Email` is unverified. This RFC does not reopen that gate. |
| Template symbols | `.template.config/template.json` `symbols` | Bool parameters are `api`, `grpc`, `web`, `yarp`, `postgres`. `templateRepository` is computed, not a parameter. No mail symbol. |
| Library split | `source/libraries/timewarp-identity/`, `source/libraries/timewarp-402/`, `source/libraries/timewarp-modules/i-module.cs`; root `Directory.Build.props` | Packable libraries. `UseIdentityPackages` / `UseX402Packages` flip to `PackageReference` when the csproj is absent. `IModule` is a static `ConfigureServices` hook. Identity is EF-free; the web app maps its rows. |
| Secret port | `source/container-apps/web/platform/protected-secrets/protected-secret-store-application.cs`, `unavailable-protected-secret-store-application.cs` | `IProtectedSecretStore`. `StorageAvailable` is false without a durable ring. Postgres module replaces the unavailable store. |
| HTTP resilience does not retry POST | `source/container-apps/aspire/projects/aspire-service-defaults/service-defaults-extensions.cs` | `ConfigureHttpClientDefaults` adds `AddStandardResilienceHandler` and calls `DisableForUnsafeHttpMethods()`. A mail send is POST. |
| No provider package | `Directory.Packages.props` and every `.csproj` | No MailKit, MimeKit, Resend, Postmark, SES, Mailgun, Azure Communication Email, or Microsoft.Graph reference. |
| HtmlRenderer is a test host, not a mail renderer | `tests/container-apps/web/web-spa-integration-tests/infrastructure/interactive-html-renderer.cs` | SPA page tests render Blazor with `HtmlRenderer`. Nothing under `platform/mail` references it. |
| Localization is not built | `kanban/to-do/665-build-typed-english-and-thai-localization-for-time-warp-apps/task.md` | Phase 1 asks for explicit language, culture, time zone, and calendar, and for rendering email outside Blazor. No catalog code in this tree. |
| Jobs are not built | `kanban/to-do/728-rfc-durable-background-jobs-scheduling-distributed-locks/task.md` | No queue library in `Directory.Packages.props`. Outbound waves are named as a consumer, not as this task's runner. |

## Objective invariants

These are not balloted. A resolution that breaks one is out of order.

1. **Header injection.** Every value that becomes a header line (addresses, subject, Reply-To, Message-Id, In-Reply-To, References, custom header names and values) rejects CR and LF. Custom header names are RFC 5322 tokens. Custom headers cannot replace `From`, `To`, `Cc`, `Bcc`, `Subject`, `Date`, `MIME-Version`, `Content-Type`, or `Content-Transfer-Encoding`. The body may contain line breaks.
2. **Zero Microsoft 365 / Entra in core mail.** Core types do not reference Graph, Entra, or Azure.Identity. An optional Graph `sendMail` adapter, if it is ever built, is a separate package that the template host does not reference.
3. **No new `.template.config/template.json` symbol.** Adapters and mail features are project or package references plus module registration. The existing `postgres` symbol stays the only persistence switch.
4. **`SmokeNoPostgres` still builds.** Mail registers and tests without a database. Durable rows exist only behind the existing `#if postgres` gate. Unrestricted production delivery requires that durable store (Decision 4); the flag-off host never sets that mode, so the build stays green.
5. **Feedback's live-send gate stands.** Task 273: do not deliver "email me a copy", an admin reply, or a status notice through a live provider until the profile email is verified or the send is rate-limited. A fenced or development sender does not trip that gate.
6. **From-address stays off `EmailMessage`.** The host configuration owns `From`. The development pickup keeps its fixed `From: no-reply@localhost` until a configured from-address exists.
7. **Lossy transports fail closed.** If a caller set a threading header or a custom header the transport cannot preserve, the send fails. The adapter does not drop it. Graph JSON `sendMail` is the case this rule exists for: Microsoft Graph's message resource accepts custom `internetMessageHeaders` only when the name starts with `x-` or `X-` (learn.microsoft.com, message resource). `Reply-To` maps to Graph's `replyTo` property. `Message-Id` is assigned by Exchange. An adapter that cannot represent `In-Reply-To` or `References` refuses the message.

## Decision 1 — Provider lineup and `MailOptions`

### What was evaluated

| Provider | Independence | Deliverability and bounces | .NET 11 / AOT | Operations | Cost shape |
| --- | --- | --- | --- | --- | --- |
| SMTP relay | Any relay, including an ESP's SMTP endpoint | No bounce webhook. Bounces are a mailbox someone must parse. | `System.Net.Mail.SmtpClient` is the wrong tool: Microsoft's documentation says not to use it for new code and names MailKit. MailKit/MimeKit is a real dependency and stays inside the SMTP package. | Simple when a relay already exists. Running Postfix is not simple. | The relay's price |
| Resend | One vendor | HTTP API. Svix-signed webhooks (`svix-id`, `svix-timestamp`, `svix-signature`). Documented `Idempotency-Key` on `POST /emails`, kept 24 hours, same key and same payload return the first response. | Small JSON. A typed `HttpClient` is enough. No vendor SDK. | API key plus domain DNS. | Usage |
| Postmark | One vendor | Transactional and broadcast message streams. Broadcast requires unsubscribe handling; Postmark can add RFC 8058 headers itself and then those headers cannot be edited. Suppressions are per stream (`HardBounce`, `SpamComplaint`, `ManualSuppression`). Bounce and subscription-change webhooks. | Small JSON. A typed `HttpClient` is enough. | Server token plus domain DNS. Stream id selects the class of mail. | Premium transactional |
| Amazon SES | An AWS account | SES v2 send, configuration-set events to SNS or EventBridge. Strong at volume once the account is out of sandbox. | The AWS SDK is large. A lean client means SigV4. | The most moving parts of the HTTP options. | Lowest at scale |
| Mailgun | One vendor | REST send plus HMAC webhooks. EU region exists. | Small HTTP API. A typed `HttpClient` is enough. | API key plus domain DNS. | Usage |
| Azure Communication Services Email | An Azure resource, not a mailbox and not Entra directory sync | REST or `Azure.Communication.Email`. Delivery events through Event Grid. | Prefer the REST shape over pulling Azure.Identity into core. The adapter package may use the SDK. | An ACS resource. Fits an app that is already on Azure. | Azure pricing |
| Microsoft 365 Graph `sendMail` | A licensed mailbox and an Entra app | A mailbox API. Throttling and sent-items behavior are Exchange's. Weak as a transactional ESP. Header mapping is lossy (invariant 7). | Graph SDK stays in the adapter package or the adapter uses HTTP. Core never references it. | Highest setup cost. Worst fit for the template's default. | An M365 license |

None of these is excluded. The question is what the template builds first, and what `MailOptions` is allowed to know.

### Options

- **A. Pick one ESP and put its settings on `MailOptions`.** Fastest path. Couples the core to that vendor's field names. The next adapter breaks the options type.
- **B. Core options stay vendor-neutral. Each adapter owns its section. Ship SMTP and one HTTP adapter first.** Proves both a MIME mapping and a JSON mapping. Later packages implement the same port.
- **C. Ship every adapter in this task's fold-in.** Maximizes choice on day one. Multiplies credentials, webhook verifiers, and fixtures before a single caller needs them.

### Author lean

**B.** Core `Mail` section holds only:

- `Sender` — `Development`, empty (unconfigured), or an adapter id the loaded package registered.
- `Delivery` — `Unrestricted` or anything else. Anything else is fenced (Decision 3).
- `FromAddress`, optional `FromDisplayName`. Required when `Sender` is not `Development`.
- `PickupDirectory`, `PublicBaseUrl` — already present.
- `AllowedDomains`, `AllowedAddresses` — the fence allowlist.

Adapter sections (`Resend:ApiKey`, `Smtp:Host`, `Smtp:Port`, `Smtp:Username`, …) live in the adapter assembly. Secret material is an environment variable, user-secrets, or a name resolved through `IProtectedSecretStore`. The options object stores a secret name or takes the value from configuration; it does not grow Entra types.

**First packages:** `TimeWarp.Mail.Smtp` (MailKit, isolated) and `TimeWarp.Mail.Resend` (typed `HttpClient`, `Idempotency-Key`, Svix webhook verification). Resend is the reference HTTP adapter because the idempotency header makes a retry safe. Postmark is the better stream model and ships next, not first: our own category and RFC 8058 endpoint (Decision 4) already classify mail, and Postmark's managed List-Unsubscribe headers cannot be edited when Postmark owns them. SES, Mailgun, ACS, and Graph stay specified and unbuilt. Graph, if built, is the only package that may reference Graph or Entra, and the template host does not reference it.

`/Admin/Mail` shows sender id, whether From is set, delivery mode, allowlist sizes, whether suppression storage is durable, and the last test-send outcome. Test-send goes through the same pipeline, so a fenced host cannot use it to escape the fence. Permission is the existing administrator permission. The page is core, not an adapter.

## Decision 2 — `EmailMessage`, headers, and templates

### Options

- **A. Keep the three-argument constructor and hang HTML, attachments, and headers off optional setters.** Call sites keep compiling. The type grows a pile of unset defaults, and "category missing" becomes a runtime surprise.
- **B. One immutable message: text body, optional HTML body, attachments, first-class threading properties, a validated header bag, and a required category. Templates are typed C# functions of `(model, RecipientPreferences)`.** Breaks the three call sites and their tests on purpose. Rendering does not need a Blazor circuit.
- **C. Render Razor components with `HtmlRenderer` and treat the HTML as the message.** Reuses components. Email clients are not that renderer. The SPA tests already special-case `HtmlRenderer` because it is not an interactive circuit. A worker (task 728) would take a Blazor stack to send mail. Plain text becomes an afterthought. Task 665 asks for the same messages outside Blazor, with explicit language, culture, time zone, and calendar.

### Author lean

**B.**

`EmailMessage` is immutable. Required: one recipient, subject, text body, category (`Transactional`, `Announcement`, `Lifecycle`). Optional: HTML body, attachments (file name, media type, bytes, optional content id), `ReplyTo`, `MessageId`, `InReplyTo`, `References`, custom headers. The constructor rejects CR/LF on every header field. Header names that the transport owns are rejected in the custom bag (invariant 1). `MessageId`, when absent, is generated at send time and returned on the result so a later reply can thread.

`RecipientPreferences` is an explicit value: language, culture, time zone id, calendar id. Templates do not read `CultureInfo.CurrentCulture` and do not read Blazor state. An `EmailTemplate<TModel>` function returns `(text, html)` from the model and those preferences. Until task 665 lands a catalog, templates are ordinary methods with that signature. When 665 lands, the methods call its typed catalog. They do not grow a second localization stack.

`IEmailSender.SendAsync` returns `EmailSendResult`: `Accepted` (provider accepted, or the development pickup wrote the file), `Fenced`, `Suppressed`. Transport failure still throws. Feedback maps `Accepted` to "email sent" and maps `Fenced` and `Suppressed` to not sent, without rolling back the filing.

One message, one logical send. A wave is not a loop inside `SendAsync` (Decision 5).

## Decision 3 — Non-production fence

### Options

- **A. Allowlist, and sink everything else.** Recipients on `AllowedDomains` / `AllowedAddresses` go to the configured sender. Everyone else is written to the pickup sink with the original `To` unchanged. Result is `Fenced`. No throw.
- **B. Redirect every message to one test mailbox.** Operators can read mail in a real client. The stored message no longer says who it was for unless a header is added, and a success result teaches the caller that the user was mailed.
- **C. Throw for anyone outside the allowlist.** Impossible to miss. Feedback then reports "email failed" for a fence that worked, because it already maps exceptions to not sent.

`Delivery=Unrestricted` is the only way out of the fence. `Development`, empty, `Staging`, and a missing value are fenced. Production is not inferred from `ASPNETCORE_ENVIRONMENT`.

### Author lean

**A.** Redirect is available later as an explicit adapter mode if an operator asks; it is not the default. The sink log matches the development sender: Information is redacted recipient and subject, body stays off Information. `/Admin/Mail` lists recent fenced sends from the sink (path, timestamp, redacted recipient, subject). The original `.eml` is the inspection copy.

## Decision 4 — Suppression, bounce, unsubscribe

### Options

- **A. Trust the ESP's suppression list and do not store our own.** Less code. SMTP has no list. Switching providers loses the list. Transactional versus announcement is the ESP's concept, not ours.
- **B. Our store is the pre-send authority. Providers notify it. Postgres when the flag is on, memory otherwise. Unrestricted delivery refuses to start without the durable store.**
- **C. Postgres only, and mail does not exist without postgres.** Breaks invariant 4. `MailModule` is already outside `#if postgres`.

### Author lean

**B.**

Ports on the core: `IEmailSuppressionStore` (hard bounce, complaint) and `IEmailOptOutStore` (per category). In-memory implementations register with mail. `PostgresDbModule` replaces them when the database is on, the same way it replaces `IProtectedSecretStore`.

Enforcement before transport:

- Hard bounce or complaint: suppress every category, including transactional. Mailing a known dead address hurts the domain.
- Opt-out: suppress `Announcement` and `Lifecycle` only.
- `Transactional` ignores opt-out.
- Category is required. There is no default that quietly counts as transactional.

RFC 8058 one-click applies to `Announcement` and `Lifecycle` only. The message carries `List-Unsubscribe` and `List-Unsubscribe-Post: List-Unsubscribe=One-Click`. The URL is an anonymous POST with a data-protection token (purpose string includes the address and the category). No login, no CSRF cookie. `Transactional` must not carry those headers. A provider that also adds its own List-Unsubscribe (Postmark broadcast) is a second line; our token endpoint remains the one that writes our store.

Webhook signature checks live in the adapter. The adapter calls the store. The core does not verify Svix or Postmark basic auth.

Without postgres the memory store dies on restart, and readiness says so. `Delivery=Unrestricted` throws at startup unless the durable store is registered. `SmokeNoPostgres` does not set `Unrestricted`, so it still builds and runs. Fenced and development hosts may use memory.

## Decision 5 — Durability and waves

### Options

- **A. Direct send on the request, with the app-wide resilience handler as the retry.** The handler disables retry for unsafe methods, and a blind POST retry can double-send on a provider with no idempotency key. Process death after commit still loses the mail.
- **B. Direct send, with retry only where the provider documents idempotency. A separate outbox port for anything that must survive the process. No runner in this RFC.**
- **C. Transactional outbox for every send, including feedback.** One atomic story. Forces a dispatcher this template does not have, and changes feedback from best-effort-after-commit into "the filing waits on the dispatcher."

### Author lean

**B.**

Feedback stays best-effort after the row is stored. A single transactional send waits for provider acceptance (or for the fence sink) inside the request.

The Resend client is a named `HttpClient`. It does not inherit POST retry from service defaults. It retries a timeout or a 5xx only when the call carries a stable `Idempotency-Key` (Resend keeps it 24 hours and requires the same payload). SMTP has no such key: one attempt, the caller may call again.

`IEmailOutbox.EnqueueAsync` stores the rendered message and the idempotency key. The core does not poll. Task 728's worker is the drainer. Announcement waves and scheduled lifecycle mail call that port; they do not loop `SendAsync`. Until 728 has a worker, the port can exist and no scheduler ships. This RFC does not take a dependency on Hangfire, TickerQ, Wolverine, or a broker.

## Decision 6 — Packaging

### Options

- **A. Keep growing `platform/mail` and reference every SDK from web-server.** One project. `SmokeNoPostgres` and every generated app compile MailKit and, later, Graph. Violates invariant 2 the moment Graph is added, and bloats the host.
- **B. A packable `TimeWarp.Mail` core that the web app always references, plus optional adapter packages the template host does not reference.** Same shape as identity: `UseMailPackages` when the csproj is absent, no new template symbol. EF mappings stay in the web postgres platform behind `#if postgres`.
- **C. A new `template.json` mail symbol with `#if mail` around the feature.** The task forbids this. Flag combinations are already `api × grpc × web × yarp × postgres`.

### Author lean

**B.**

`source/libraries/timewarp-mail/` holds the message, the sender port, the result, the fence, the development and unconfigured senders, the suppression ports, the in-memory stores, and the template delegate. `web-server` always references it, the way it references identity. No `#if` and no new symbol.

`TimeWarp.Mail.Smtp` and `TimeWarp.Mail.Resend` are packable and absent from web-server's references. Adding one is a `ProjectReference` or `PackageReference` plus a module registration. The Graph package is specified the same way and is not created in the first wave.

The core library does not reference EF, Graph, Entra, MailKit, or an HTTP vendor SDK.

## Reviewer opinions

Independent ballots. The author did not rewrite them. Full text is also in the sidecar next to this file.

### grok-architecture — 2026-12-31
**Overall:** All six leans hold; Decision 6 is the identity package switch, which web-server does not use.

**Decision 1 (provider lineup and MailOptions):** B — `MailOptions` is only `Sender`, `PickupDirectory`, and `PublicBaseUrlUri`, and `MailModule` maps the ordinal string `Development` to `DevelopmentEmailSender` and every other value, including empty, to `UnconfiguredEmailSender`. Vendor fields on that type are the break the next adapter would cause. Shipping every adapter would be the first MailKit, Graph, or ACS reference in `Directory.Packages.props`, which has none, and would put Graph on the host against invariant 2. Resend is the right first HTTP adapter because `ConfigureHttpClientDefaults` calls `DisableForUnsafeHttpMethods`, so a POST is not retried unless that named client opts in with a stable `Idempotency-Key`. The core module must not name Resend or Smtp. An adapter replaces `IEmailSender` after `MailModule`, the same `RemoveAll` pattern `PostgresDbModule` uses for stores.

**Decision 2 (EmailMessage and templates):** B — The only production constructors are the three-argument `new EmailMessage(email, subject, body)` in `TrySendCopyAsync`, `SendReplyAsync`, and `SendStatusChangeAsync`. Category cannot be an optional setter, because Decision 4 has no default that counts as transactional. `HtmlRenderer` is the SPA test host (`InteractiveHtmlRenderer` exists because the static renderer is not a circuit), and nothing under `platform/mail` references it. Task 665 asks for email rendered from explicit language, culture, time zone, and calendar outside Blazor, and this tree has no catalog (`IAccountText`, `LocalizationState`, and `messages.yaml` are absent). A worker must not take a Blazor stack to send mail. One recipient means the constructor rejects list syntax (comma), not only CR/LF. Today only CR/LF in `to` and `subject` throw, so a second address can ride in `To`.

**Decision 3 (recipient fence):** A — A fence must not throw. `TrySendCopyAsync` and `FeedbackFilerMail.TrySendAsync` catch every exception except `OperationCanceledException`, log a failed send, return false, and do not roll back the row. A throw (C) is indistinguishable from `UnconfiguredEmailSender` (`InvalidOperationException("No mail provider is configured")`). A redirect (B) drops the original `To` unless a header is added, and a success result would set `EmailCopySent`. The sink keeps `To`, which is what `DevelopmentEmailSender` already writes. Only `Delivery=Unrestricted` leaves the fence. `appsettings.Development.json` sets `Mail:Sender` to `Development` and `PickupDirectory` to `""`, and `program.cs` does not read `ASPNETCORE_ENVIRONMENT` for mail. Allowlisted recipients still go to the configured sender. When that sender is Resend or SMTP, the send is live. Invariant 5's sentence that a fenced sender does not trip the task 273 gate is false for that path. The three feedback call sites stay behind the verified-address or rate-limit gate even when the address is allowlisted. The development sender and the non-allowlisted sink do not trip it.

**Decision 4 (suppression and unsubscribe):** B — `IProtectedSecretStore` is the pattern already in the host. `UnavailableProtectedSecretStore.StorageAvailable` is false, and its Design says postgres off, or postgres on with no connection string, keeps that type. `PostgresDbModule` returns before any `RemoveAll` when the connection string is empty, then replaces `IProtectedSecretStore` only inside that path. `program.cs` calls `MailModule` at line 215 and `PostgresDbModule` at lines 218–220 inside `#if postgres`, so a mail registration can be replaced. Option C would put `MailModule` inside that `#if` and break `SmokeNoPostgres`. An ESP-only list (A) leaves SMTP with nothing and drops the list on a provider change. Unrestricted startup must see a durable-store flag in the style of `StorageAvailable`, not the compile symbol. The one-click POST must not carry antiforgery metadata: `UseAntiforgery` is on the pipeline, and FastEndpoints antiforgery is not enabled host-wide. Data-protection keys are persisted only from `PostgresDbModule` (`PersistKeysToDbContext`). A fenced host with no connection string that still emits `List-Unsubscribe` will mint tokens the next process cannot read.

**Decision 5 (durability and waves):** B — The filing is stored before `TrySendCopyAsync`. A failed send returns `EmailCopySent` false and does not call `RollBackAsync`. The app-wide handler is not a mail retry: `AddStandardResilienceHandler` plus `DisableForUnsafeHttpMethods` already refuses to retry POST. A named Resend client still receives that pipeline unless fold-in replaces it. Retry of a timeout or a 5xx belongs only on that client, and only with a stable `Idempotency-Key`. SMTP stays one attempt. An outbox for every send (C) would make the filing wait on a dispatcher task 728 has not built. `Directory.Packages.props` has no Hangfire, TickerQ, or Wolverine pin, and task 728 names outbound waves as its consumer. `IEmailOutbox` stays a port. EF mappings stay in the postgres platform behind `#if postgres`, which is how `timewarp-identity` stays EF-free while `web-infrastructure` maps its rows.

**Decision 6 (packaging):** B — The package split is right, and the author's reference sentence is not. `web-server.csproj` has no `TimeWarp.Identity` project or package reference. The switch that works is `UseIdentityPackages` in root `Directory.Build.props`: it becomes true only when `source/libraries/timewarp-identity/timewarp-identity.csproj` is absent. The dual `ProjectReference` / `PackageReference` lives on `web-application.csproj` (and on `web-domain`, `web-contracts`, and `web-infrastructure`). `template.json` excludes `source/libraries/timewarp-identity/**`, `timewarp-402/**`, and `timewarp-modules/**` under condition `(true)`. The file contains no `mail` token. Bool parameters are `api`, `grpc`, `web`, `yarp`, and `postgres`. No new symbol is required. `TimeWarp.Mail` can follow that shape if the direct dual-mode reference is on `web-application` and on `web-server`. Feedback handlers and `EmailMessage` are `*-application.cs`, compiled into `web-application` by `feature-filename-grammar.g.props`. `MailModule` and `program.cs` are the server side. `MailModule` is `internal` today, so the cross-assembly call has to be public. `web-spa.csproj` references `web-contracts` only, so the core package stays out of the trimmed WASM app. Adapter packages stay off both csprojs, which is what keeps MailKit and Graph out of the framework-dependent server publish. The server is not a Native AOT publish (`Directory.Build.props`); the weight constraint is still real. No project under `source/libraries` has a `FrameworkReference` to `Microsoft.AspNetCore.App`. `HttpAppBaseUrlAccessor` stays in the host: its Design is the YARP forwarded-header policy, and `program.cs` already calls `AddHttpContextAccessor` again at line 229. The namespace has to be `TimeWarp.Mail`. `sourceName` is `TimeWarp.Architecture`, and the global usings in `web-application` and `web-server` are `TimeWarp.Architecture.Mail`, which generation would rewrite. An excluded package under that rewritten name would not match.

**Anything the author missed:** The evidence matrix rows I re-opened match the tree, with two precision limits. `PostgresDbModule` replaces `IProtectedSecretStore` only when a connection string is present, not whenever `#if postgres` is compiled. Task 273's written gate is the unverified `Profile.Email` on "email me a copy"; widening it to admin reply and status matches the same lookup, but "a fenced sender does not trip that gate" contradicts Decision 3 A whenever the allowlist forwards to a live sender. `DevelopmentEmailSender` returns successfully when `PickupDirectory` is empty (log only, no file). Decision 2's `Accepted` text covers "the pickup wrote the file" and omits that path, which is the committed Development setting and today still yields `EmailCopySent` true. "`web-server` always references it, the way it references identity" is false. Fold-in of B also has to exclude `source/libraries/timewarp-mail/**` in the same `template.json` modifier, add the csproj beside `timewarp-identity` in `timewarp-architecture.slnx`, delete or stop globbing the moved `platform/mail` files (the layer props would compile them twice), and add a `PackageVersion` that reads `$(TimeWarpPlatformVersion)`. `TimeWarpStampPlatformPins` rewrites every such version, but `PlatformPinRules.PlatformPinIncludeFragments` and `PlatformPinCount` (11, asserted equal in `platform-pin-rules-tests`) classify only that hand list. A pin that is not on the list is not checked. `IEmailSuppressionStore` needs an explicit durability flag; registering some `IEmailSuppressionStore` cannot by itself tell memory from EF. The `/Admin/Mail` page cannot live in the library or in the SPA alone: the SPA has no server reference, so the page needs a host contract and endpoint, and the library stays UI-free.

### grok-deliverability — 2026-12-31
**Overall:** SMTP plus Resend is earned, and fail-closed headers are right. Decision 4 must be corrected: when Postmark owns unsubscribe, our token URL is not the one-click target.
**Decision 1 (provider lineup and MailOptions):** B — Neutral core options, with SMTP and Resend first, is the right cut. Resend documents `Idempotency-Key` on `POST /emails`, kept 24 hours: the same key and payload return the first response, a changed body is `409 invalid_idempotent_request`, an in-flight duplicate is `409 concurrent_idempotent_requests`, and the key is 1–256 characters. Postmark broadcast streams require unsubscribe handling (`UnsubscribeHandlingType` defaults to `Postmark`), and while Postmark manages that, article 1299 says the List-Unsubscribe headers cannot be edited. That is a real reason to ship Resend's transactional API before Postmark. The Resend package has to call `POST /emails` or batch, not Resend Broadcasts, which add one-click headers themselves. SMTP is the right MIME proof and is not a finished Unrestricted path: it still has no bounce intake, so hard bounces never reach the store.
**Decision 2 (EmailMessage and templates):** B — An immutable message, a required category, text plus optional HTML, and a template function of `(model, RecipientPreferences)` fit the three feedback call sites and task 665. Do not use `HtmlRenderer`. The constructor must take one addr-spec, not only reject CR/LF. Today's `EmailMessage` trims `to` and rejects CR/LF in `to` and `subject`, and `a@b.example, c@d.example` is still one header line that SMTP can turn into two recipients, which walks the fence. `List-Unsubscribe` and `List-Unsubscribe-Post` are not reserved, so the custom bag can stamp one-click onto `Transactional`. Only the category policy may set them. The copy, reply, and status sends (`TrySendCopyAsync`, `SendReplyAsync`, `SendStatusChangeAsync`) are `Transactional`. `EmailSendResult` needs a place for `MessageId`; the three statuses do not have one. Reject CR/LF in `FromAddress` and `FromDisplayName` when options bind. Invariant 1 names From, and those fields are not on `EmailMessage`.
**Decision 3 (recipient fence):** A — Deliver the allowlist and sink everyone else, keeping the original To and returning `Fenced`. Feedback maps any non-cancellation exception to not sent, so throwing (C) reports a failure for a fence that worked. Redirect (B) hides the real recipient and a success result says the user was mailed. The sink must not be a directory an MTA scans. Reusing `PickupDirectory` as a Postfix or IIS pickup folder would send the fenced mail. Match `AllowedDomains` on parsed DNS labels, case-insensitive, never as a substring.
**Decision 4 (suppression and unsubscribe):** B, corrected — Our store stays the pre-send authority. A hard bounce or complaint suppresses every category, an opt-out suppresses only `Announcement` and `Lifecycle`, and `Delivery=Unrestricted` refuses to start on the memory store. The Postmark sentence does not stand. Default broadcast handling does not add a second List-Unsubscribe line beside ours. Article 1299 says those headers cannot be edited when Postmark manages them, so the mailbox POSTs to Postmark. Our store learns that only from the subscription-change webhook. `Custom`, after Postmark approves the account, is the mode where our HTTPS token URL is the POST target, and then Postmark does not inject the headers. The endpoint has to implement RFC 8058, not only "anonymous POST, no CSRF": an angle-bracket HTTPS URI, no redirect, body `List-Unsubscribe=One-Click` as `application/x-www-form-urlencoded`, `200` or `202` with an empty body, GET does not opt out, a repeat POST still succeeds, and the data-protection token must verify months later. Announcement and Lifecycle also need a visible unsubscribe in the body. `Transactional` must not carry the headers. `PublicBaseUrl` has to be HTTPS before those headers are added. Normalize the address before a suppression lookup, and do not store a soft bounce as a hard one. Graph JSON `sendMail` cannot carry `List-Unsubscribe`: the API error is `InvalidInternetMessageHeader` unless the name starts with `x-` or `X-`. A Graph adapter therefore fails closed for `Announcement` and `Lifecycle` under invariant 7.
**Decision 5 (durability and waves):** B — Feedback stays best-effort after the row is stored. The three send sites already pass `CancellationToken.None` and treat non-cancellation failures as not sent. Retry a Resend timeout or 5xx only with one idempotency key minted for that logical send. A named `HttpClient` still gets `ConfigureHttpClientDefaults`. POST is not retried by the standard handler only because `service-defaults-extensions.cs` calls `DisableForUnsafeHttpMethods()` inside `AddStandardResilienceHandler` (lines 66–69). The attempt timeout and circuit breaker still wrap that client unless the registration removes them. Do not retry `409 invalid_idempotent_request`. Retry `409 concurrent_idempotent_requests` later. `429` is not a 5xx; back off. SMTP stays one shot. An outbox port with no runner is right: task 728 is not in this tree, and `Directory.Packages.props` has no queue package.
**Decision 6 (packaging):** B — MailKit, Svix verification, and any future Graph reference belong in adapter packages the template host does not reference. That keeps invariant 2 and leaves `SmokeNoPostgres` free of those libraries. No new template symbol. Webhook routes ship with the adapter that checks the signature. The core only exposes the store ports.
**Anything the author missed:** Confirmed: Resend's idempotency page matches the claim above, including the two 409s and the 256-character cap (https://resend.com/docs/dashboard/emails/idempotency-keys). Resend's `headers` object accepts a caller-supplied `List-Unsubscribe` on that API. Postmark's message-streams API says broadcast streams require unsubscribe management and default to `Postmark`; transactional streams default to `none`, and an approved account may set `Custom`. Article 1299 confirms managed List-Unsubscribe headers cannot be edited, and that a sender who manages their own must supply the headers. Suppressions are per stream, with reasons `HardBounce`, `SpamComplaint`, and `ManualSuppression`. The suppressions API says a `SpamComplaint` suppression cannot be deleted. The Learn message resource says custom internet headers must start with "x-"; the runtime error text is "should start with 'x-' or 'X-'", so the RFC's `x-` or `X-` wording matches the API, not the shorter doc sentence. The same error is what Graph returns for `List-Unsubscribe`, `In-Reply-To`, and `References` placed in `internetMessageHeaders`. The resource has a `replyTo` property. I did not confirm from the current page that `internetMessageId` is unsettable, or that the 2022 `InvalidInternetMessageHeaderCollection` cap of five custom headers is still enforced. `DisableForUnsafeHttpMethods()` is on the standard resilience handler as cited. No MailKit, MimeKit, Resend, Postmark, SES, Mailgun, ACS, or Graph package is referenced. `MailModule` is outside `#if postgres`. The development sender writes `From: no-reply@localhost` and logs the recipient at Information with `[PersonalData]`. The header test rejects CR/LF in `to` and `subject` and allows a line break in the body. Gaps to fold in: one addr-spec; reserve the two unsubscribe header names; body unsubscribe plus a no-redirect, long-lived, HTTPS one-click POST; pass those headers through the provider so its DKIM signature covers them, and fail closed if the provider drops them; Unrestricted SMTP needs a bounce intake before it is treated as equal to Resend; Unrestricted should also refuse a From domain the provider has not verified, because SMTP will not; canonicalise addresses; ignore soft bounces; keep the fenced sink off any MTA pickup path; and do not describe the Resend client as free of the standard resilience handler.

### grok-adversarial — 2026-12-31
**Overall:** Dissent on fencing the development sender and on extracting a packable core now; the other leans hold once Resend is not first by default.
**Decision 1 (provider lineup and MailOptions):** B, but not Resend-first — neutral core options plus SMTP and one HTTP adapter are right; the idempotency header does not pick the vendor. `MailOptions` must stay free of vendor fields, and core must not reference Graph or Azure.Identity (invariant 2). Resend's `Idempotency-Key` on `POST /emails` is real (kept 24 hours, same payload, 409 when the payload differs: https://resend.com/docs/dashboard/emails/idempotency-keys). Postmark documents that it has no such key (https://postmarkapp.com/support/article/what-is-an-idempotency-key). Decision 5 already accepts one attempt when a transport has no key, and the only caller is one best-effort `SendAsync` after commit. Task 728 has no drainer yet, so the header does not earn a reference adapter. The Postmark reason is also narrower than the lean states: List-Unsubscribe is immutable only while Postmark manages unsubscribes; the documented alternative is to manage them yourself and send the headers (https://postmarkapp.com/support/article/1299-how-to-include-a-list-unsubscribe-header), which is the mode Decision 4's token endpoint needs. Wiring a live `Mail:Sender` the way `mail-module-server.cs` describes also fights invariant 5: task 273 requires a verified address or a rate limit before "email me a copy" goes live, and profile email is still an unverified string (`update-profile-contracts.cs` sets `Email`; nothing in the tree records that it was verified).
**Decision 2 (EmailMessage and templates):** B — one immutable message and a typed `(model, RecipientPreferences)` function match task 665 (explicit language, culture, time zone, and calendar, rendered outside Blazor) and the code (`interactive-html-renderer.cs` is a SPA page-test host; `platform/mail` does not reference it). Breaking the three `new EmailMessage(to, subject, body)` call sites is already required. `EmailSendResult` is the weak part of this lean: see the missed item.
**Decision 3 (recipient fence):** D, not A, B, or C — fence only a sender that can leave the process; `Sender=Development` and the unconfigured sender stay as they are. A missing `Delivery` value is not `Unrestricted`, and the committed Development file sets `Sender` to `Development` with `PickupDirectory` `""` and no allowlist (`appsettings.Development.json`). Every local recipient is therefore outside the allowlist. The development sender returns without writing a file when that directory is empty, and any file it does write uses `From: no-reply@localhost` (`development-email-sender-server.cs`). The sink then has no `.eml` for `/Admin/Mail` to list, and a configured `FromAddress` never appears on the inspection copy. The development sender opens no socket, so it cannot mail the world; fencing it only disables the pickup the template already ships. For a live adapter, an allowlist-or-sink policy is fine, but a fenced send has to take the path that already means "not sent" (Decision 3's option C, or a dedicated exception the feedback catch treats as false). Option A's "no throw" does not.
**Decision 4 (suppression and unsubscribe):** B — the "Unrestricted blocks a postgres app that only sends transactional mail" objection does not survive. `PostgresDbModule` swaps in EF stores only when a connection string exists and returns before any swap when it does not (`postgres-db-module-server.cs`); a connected postgres host is the one that gets the durable store, and hard-bounce suppression is defined to cover transactional mail. The startup check has to run after that module (`program.cs` registers `MailModule` at line 215 and `PostgresDbModule` at line 219). A check inside `MailModule.ConfigureServices` would still see the memory store and would then block the postgres app the lean is trying to allow.
**Decision 5 (durability and waves):** B — feedback stays best-effort after the row is stored, and `ConfigureHttpClientDefaults` already puts `DisableForUnsafeHttpMethods` on every factory client (`service-defaults-extensions.cs`), so a blind POST retry is not the app default. A named Resend client inherits that handler; it does not need a false "does not inherit" claim. Adding a second retry is justified only with a frozen body and a stable key. `IEmailOutbox` as a port with no poller matches task 728, as long as no announcement sender calls it before a drainer exists.
**Decision 6 (packaging):** D, not B — keep the core in `platform/mail` and put SMTP, Resend, Postmark, and Graph in assemblies `web-server` does not reference. `MailModule.ConfigureServices` is called once, from `web-server/program.cs`. The API host does not register it. Identity's packable split exists because `template.json` excludes `source/libraries/timewarp-identity/**` (and the 402 and modules trees) and because API and web projects both reference it. Copying that now either packs mail source into every generated app or excludes it and breaks `dev template-smoke` until a NuGet package is published. Task 665 phase 4 already waits for a second consumer before extracting. Separate unreferenced adapter projects still keep MailKit and Graph off the host, which is what invariants 2 and 3 actually require. No new `template.json` symbol.
**Anything the author missed:** `EmailSendResult` with no throw on `Fenced` makes feedback report the copy as sent. `TrySendAsync` (`feedback-filer-mail-application.cs`) and `TrySendCopyAsync` (`submit-feedback-handler-application.cs`) `await SendAsync(...)` and then `return true`. Changing `Task` to `Task<EmailSendResult>` does not break those lines, and awaiting a generic task does not warn when the value is discarded. `UnconfiguredEmailSender` throws on purpose so `EmailCopySent` stays false (`unconfigured-email-sender-server.cs`). A fence that returns `Fenced` and does not throw undoes that, and the default Development pickup (empty directory, fixed `From: no-reply@localhost`) is the sink those fenced messages would be written to, so the admin inspection copy is missing as well.

## Tally

| # | Topic | grok-architecture | grok-deliverability | grok-adversarial | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | Provider lineup and MailOptions | B | B | B, not Resend-first | resolved 2026-12-31: B, Resend first |
| 2 | EmailMessage and templates | B | B | B | resolved 2026-12-31: B, refined |
| 3 | Recipient fence | A | A | D (do not fence Development) | resolved 2026-12-31: A for live senders only |
| 4 | Suppression and unsubscribe | B | B, corrected | B | resolved 2026-12-31: B, corrected |
| 5 | Durability and waves | B | B | B | resolved 2026-12-31: B, refined |
| 6 | Packaging | B, with reference corrections | B | D (keep core in the app) | resolved 2026-12-31: B, refined |

## Resolution

Maintainer resolution for the dissent and the corrections the ballots verified. Claims re-checked against this worktree or the cited page on 2026-12-31 are marked checked.

### Decision 1 — B, Resend first

Neutral core options. SMTP and Resend are the first adapter packages. The core module does not name either vendor. An adapter replaces `IEmailSender` after `MailModule`, the same replacement pattern `PostgresDbModule` uses for stores.

Resend stays first despite the adversarial dissent. Postmark's support article "What is an Idempotency Key?" says Postmark does not currently support an idempotency key (checked: https://postmarkapp.com/support/article/what-is-an-idempotency-key). Decision 5's retry needs one provider that documents a key. Resend documents `Idempotency-Key` on `POST /emails` for 24 hours, same payload, `409` when the payload differs (checked: https://resend.com/docs/dashboard/emails/idempotency-keys). The Resend package calls that transactional send or batch, not Resend Broadcasts.

SMTP ships in the same wave as the MIME proof. It is not an `Unrestricted` sender until a bounce intake is registered, because SMTP has no complaint webhook. `Unrestricted` also requires the durable suppression store (Decision 4).

`FromAddress` and `FromDisplayName`, when added, reject CR and LF. They are not on `EmailMessage`.

Postmark, SES, Mailgun, ACS, and Graph stay specified and unbuilt. Graph, if a later task adds it, is the only package that may reference Graph or Entra, and the template host does not reference it. Checked: `Directory.Packages.props` and the csproj files contain no MailKit, MimeKit, Resend, Postmark, SES, Mailgun, ACS, or Graph reference.

### Decision 2 — B, refined

Immutable message, required category, text plus optional HTML, attachments, first-class threading properties, a validated custom-header bag, and `EmailTemplate<TModel>` of `(model, RecipientPreferences)`. No `HtmlRenderer`. Checked: `platform/mail` does not reference it; the SPA test host does.

Refinements, all binding on the child that changes the type:

- `To` is one bare addr-spec. Fold-in on this task, in `email-message-application.cs`, requires exactly one `@` and a dot-atom on each side. Comma, semicolon, angle brackets, a second `@` (`a@b@example.com`), and every Unicode whitespace character are rejected, including a non-breaking space. The address is stored unchanged. `EmailMessage_Should_RejectASecondRecipient`, `EmailMessage_Should_RejectAMalformedAddress`, and `EmailMessage_Should_RejectNonAsciiWhitespace` cover that.
- `List-Unsubscribe` and `List-Unsubscribe-Post` are not custom headers. Only the category policy sets them, and only on `Announcement` and `Lifecycle`.
- `EmailSendResult` carries the `MessageId` used on the wire.
- `Accepted` includes the development sender's log-only completion when `PickupDirectory` is empty. Checked: that sender returns after the log. Feedback today treats that completion as sent.
- The three feedback call sites return true only for `Accepted`. A discarded result is a bug. The same change that returns `EmailSendResult` updates `TrySendCopyAsync`, `SendReplyAsync`, and `SendStatusChangeAsync`, and a test shows `Fenced` and `Suppressed` leave the filing in place and report the mail as not sent. Checked: both methods await `SendAsync` and then `return true`, so a new result type would not force them to branch.

### Decision 3 — A for live senders only

The adversarial third option wins for `Development` and the unconfigured sender. Both stay as they are. Checked: `appsettings.Development.json` sets `Sender` to `Development` and `PickupDirectory` to `""`, and the development sender opens no socket. Fencing that sender would mark every local recipient `Fenced` and would turn today's successful log-only copy into "not sent".

A sender that can leave the process is fenced unless `Mail:Delivery` is `Unrestricted`. Missing, empty, `Development`, and `Staging` are fenced. The host does not infer this from `ASPNETCORE_ENVIRONMENT`. Checked: `program.cs` does not.

Allowlisted recipients go to that sender. Everyone else is written to `Mail:FenceDirectory` with the original `To`, and the result is `Fenced`, not a throw. `FenceDirectory` is its own setting, not `PickupDirectory`, so the inspection copy is not a directory an MTA scans. Startup fails if a live sender is fenced and `FenceDirectory` is empty. Domain matching is a parsed DNS label, case-insensitive, never a substring. One addr-spec is what the fence compares. An allowlist match is not an unsubscribe waiver. `Announcement` and `Lifecycle` still refuse before transport when Decision 4 has no unsubscribe path, including on a memory-backed host.

A fence still does not throw. Checked: `TrySendCopyAsync` and `FeedbackFilerMail.TrySendAsync` catch every exception except `OperationCanceledException` and return false, which is also what `UnconfiguredEmailSender` produces. A fence must not look like a missing provider. The call-site rule in Decision 2 is what keeps `Fenced` from being reported as sent. The unsubscribe refusal in Decision 4 is separate: it throws before transport, and that same catch reports the mail as not sent.

An allowlisted live send of feedback still obeys the verified-address or rate-limit gate. The fence does not waive it. A sink of a non-allowlisted recipient does not trip it, because nothing left the process.

### Decision 4 — B, corrected

Our stores are the pre-send authority. In-memory implementations register with mail. `PostgresDbModule` replaces them only when a connection string is present. Checked: that module returns before `RemoveAll` when the connection string is empty, and `program.cs` calls `MailModule` (line 215) before `PostgresDbModule` (line 219). The durability signal is an explicit flag in the style of `IProtectedSecretStore.StorageAvailable`, not "some store was registered" and not the `postgres` compile symbol. The unrestricted-startup check runs after `PostgresDbModule`. A check inside `MailModule` would still see the memory store and would refuse the postgres host this decision allows.

Hard bounce and complaint suppress every category. Opt-out suppresses `Announcement` and `Lifecycle` only. Soft bounces are not suppressions. Addresses are normalized before lookup.

`Delivery=Unrestricted` throws at startup unless the durable store is the one registered. `SmokeNoPostgres` does not set `Unrestricted`.

RFC 8058 one-click is an anonymous POST. The URI is HTTPS, written in angle brackets. The endpoint does not redirect. The body is `List-Unsubscribe=One-Click` as `application/x-www-form-urlencoded`. Success is `200` or `202` with an empty body. GET does not opt out. A repeat POST still succeeds. Announcement and Lifecycle also carry a visible unsubscribe in the body when the headers are sent. Transactional carries neither header.

`Announcement` and `Lifecycle` do not reach transport unless one unsubscribe path is available. The application endpoint is available only when `PublicBaseUrl` is HTTPS and the data-protection ring is the durable postgres ring. The other path is verified provider-managed unsubscribe handling: the adapter has confirmed that the provider accepts the one-click POST for that message. When neither path is available, `NonTransactionalSendGuard.RequireUnsubscribePath` throws before transport. Omitting `List-Unsubscribe` and `List-Unsubscribe-Post` and sending anyway is a failure. Decision 3's allowlist does not waive this, including on a memory-backed host. The category values are `MailCategory`. Transactional always passes the guard.

The data-protection ring is durable only when postgres persists it. A token minted on the memory ring would not verify in the next process, so that ring is not a working application endpoint. `non-transactional-send-guard-tests.cs` covers both missing prerequisites with no verified provider path: the durable ring is absent, and `PublicBaseUrl` is not HTTPS. Each refuses `Announcement` and `Lifecycle` and still allows `Transactional`.

When a provider manages List-Unsubscribe itself (Postmark's default broadcast handling; article 1299 says those headers cannot be edited), the mailbox POSTs to the provider. Our store learns from that provider's subscription webhook. Our token URL is the POST target only when we supply the headers (Postmark `Custom` after the account is approved, or Resend's caller-supplied `headers`). Checked: Postmark message streams require unsubscribe handling on broadcast and default transactional streams to none.

Graph JSON `sendMail` cannot carry `List-Unsubscribe` in `internetMessageHeaders` (the message resource requires a name starting with `x-` or `X-`). A Graph adapter fails the send for `Announcement` and `Lifecycle` rather than dropping the header. It is not in the first wave.

### Decision 5 — B, refined

Direct send inside the request. Feedback stays best-effort after the row is stored. Checked: the filing is stored before `TrySendCopyAsync`, and a failed send does not roll the row back.

`Microsoft.Extensions.Http.Resilience` 11.1.0 documents `DisableForUnsafeHttpMethods` as disabling retry for POST, PATCH, PUT, DELETE, and CONNECT (checked in the package XML). `service-defaults-extensions.cs` calls it inside `AddStandardResilienceHandler`. A named mail client still receives `ConfigureHttpClientDefaults` unless the adapter removes those handlers. The standard handler is not a mail retry. An extra retry exists only on the Resend client, only for a timeout or a 5xx, only with one idempotency key minted for that logical send and a frozen body. Do not retry `409 invalid_idempotent_request`. A later retry is allowed for `409 concurrent_idempotent_requests`. `429` backs off; it is not a 5xx. The attempt timeout and the circuit breaker may stay. SMTP is one attempt.

`IEmailOutbox` and announcement or lifecycle waves are deferred until task 728 has a worker. No scheduler ships here, and no child is filed for a runner. No Hangfire, TickerQ, or Wolverine.

### Decision 6 — B, refined

Extract `TimeWarp.Mail`. The adversarial "keep it in `platform/mail`" dissent is not adopted: an adapter package that references `web-application` inverts the dependency, and the template host must not compile MailKit or Graph.

Corrections, checked, and binding on the extraction child:

- `web-server.csproj` does not reference `timewarp-identity`. Mail's dual `ProjectReference` / `PackageReference` goes on `web-application` (the message and the feedback callers) and on `web-server` (`MailModule`). `UseMailPackages` follows `UseIdentityPackages` in root `Directory.Build.props`: true only when the csproj is absent.
- `.template.config/template.json` excludes `source/libraries/timewarp-identity/**`, `timewarp-402/**`, and `timewarp-modules/**` under condition `(true)` (lines 63–65). The new library is excluded in that same modifier. That is not a new template symbol. Bool parameters stay `api`, `grpc`, `web`, `yarp`, `postgres`.
- The namespace is `TimeWarp.Mail`. `sourceName` is `TimeWarp.Architecture`, so a template-source namespace `TimeWarp.Architecture.Mail` would be rewritten in generated apps and would not match a packed assembly.
- Add `PackageVersion Include="TimeWarp.Mail" Version="$(TimeWarpPlatformVersion)"` beside the other platform pins in root `Directory.Packages.props`. `TimeWarpStampPlatformPins` in `timewarp-architecture-template.csproj` replaces every `Version="$(TimeWarpPlatformVersion)"` in that props text. It does not consult `PlatformPinIncludeFragments`. That list and `PlatformPinCount` (11 today, asserted by `platform-pin-rules-tests`) are what smoke validation matches, so both gain `TimeWarp.Mail` in the same change. `platform-pin-rules-tests` stays the regression check.
- `MailModule` is public. The moved files are removed from the web glob so they are not compiled twice. The project is in `timewarp-architecture.slnx`.
- `HttpAppBaseUrlAccessor` stays in the host. The library is UI-free and EF-free. `/Admin/Mail` is a host contract and a page, not a type in the library. `web-spa` does not reference the library.
- The library does not take `Microsoft.AspNetCore.App`. Logging and options are extension packages. HTTP stays in the adapter packages.

## Fold-in

On this task: Design regions on the current mail types, the bare addr-spec guard, `MailCategory`, `NonTransactionalSendGuard`, and three child kitchens (`Lands-with: 726`). The children implement the library, the fence and suppression pipeline (calling the guard before transport), and the two adapters. Postmark, SES, Mailgun, ACS, Graph, and the outbox wait. See `work.md`.
