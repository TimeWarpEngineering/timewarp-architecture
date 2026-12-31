# RFC: Production Email

## Description

Production applications built on `timewarp-architecture` outgrow development-only `.eml` pickup files as soon as they deploy: they need reliable transactional email, workflow notifications, HTML + plain-text multipart messages, attachments, localization-aware templates, strict non-production recipient fencing so staging and preview deployments never email real external users, bounce/suppression and unsubscribe compliance, and optional administrator announcement or scheduled lifecycle emails.

Today `timewarp-architecture` ships only a minimal plain-text mail seam under `source/container-apps/web/platform/mail/`:

- `source/container-apps/web/platform/mail/email-message-application.cs` — `EmailMessage(string to, string subject, string body)` with CRLF header-injection guards, plain-text body only, no HTML alternative, no attachments, no `Reply-To` or RFC 5322 threading/custom headers, and no message category/metadata.
- `source/container-apps/web/platform/mail/i-email-sender-application.cs` — `IEmailSender.SendAsync(EmailMessage, CancellationToken)`.
- `source/container-apps/web/platform/mail/development-email-sender-server.cs`, `unconfigured-email-sender-server.cs`, `mail-options-server.cs`, and `mail-module-server.cs` — `.eml` pickup-directory output in development and an unconfigured guard elsewhere, with zero production delivery adapters.
- `source/container-apps/web/features/feedback/feedback-filer-mail-application.cs` (plus feedback status/reply handlers) — currently the sole consumer in the template.

This RFC evaluates from first principles how outbound production email should be designed, packaged, and wired in `.NET 11` / TimeWarp applications across five areas:

1. **Rich `EmailMessage` & templating:** HTML + plain-text multipart email, typed templates renderable outside an interactive Blazor circuit, attachments, standard RFC 5322 threading & custom headers (`Reply-To`, `Message-Id`, `In-Reply-To`, `References`, and validated custom headers with strict CRLF header-injection guards so future inbound reply threading or attribution/bridge features plug in cleanly without changing the core outbound `EmailMessage` contract), and message classification (transactional vs suppressible announcement/lifecycle email).
2. **Swappable, vendor-neutral delivery adapters (zero M365 coupling):** Open merit-based evaluation of production delivery adapters across **SMTP**, **Resend**, **Postmark**, **Amazon SES**, **Mailgun**, **Azure Communication Services**, and **optional Microsoft 365 Graph `sendMail`**, alongside the existing `.eml` development pickup sender. Core email must have **zero dependency on Microsoft 365 or Entra** (just as Entra authentication and directory sync are optional so apps can run with zero Microsoft 365 footprint); M365 Graph `sendMail` is strictly one optional, isolated, swappable adapter.
3. **Non-production recipient fencing:** Fail-safe domain/address allowlist fencing so non-production environments cannot accidentally send email to real external recipients.
4. **Suppression, bounce & unsubscribe management:** Hard-bounce/complaint suppression tracking, RFC 8058 one-click `List-Unsubscribe` / preference handling for non-transactional email, and pre-send pipeline enforcement.
5. **Modular a-la-carte library packaging & optional announcement/lifecycle email boundaries:** Composable package boundaries (avoiding `.template.config/template.json` feature-flag proliferation) and clean handoff seams between single-message dispatch and multi-recipient or scheduled email waves.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 726 --routine rfc`):

1. **Decision 1 — Open provider evaluation, adapter lineup, and `MailOptions` configuration shape:**
   - Evaluate candidate production delivery providers on engineering merit — **SMTP**, **Resend**, **Postmark**, **Amazon SES**, **Mailgun**, **Azure Communication Services**, and **optional Microsoft 365 Graph `sendMail`** — across vendor independence, deliverability, bounce/complaint webhook ergonomics, `.NET 11` / AOT cleanliness (lean typed `HttpClient` / protocol adapters vs heavy vendor SDKs), operational simplicity, and cost.
   - Decide which adapters ship first, how provider credentials and secrets bind cleanly (`IConfiguration` / `ProtectedSecret`) with **zero coupling between core mail and Entra/M365 identity or directory sync** (ensuring any optional M365 Graph mail adapter stays completely isolated and self-contained), and how `/Admin` surfaces mail readiness and test-send diagnostics.
2. **Decision 2 — Rich `EmailMessage`, RFC 5322 threading/custom headers, and template rendering model (coordinating with task `665` localization):**
   - Define the upgraded outbound `EmailMessage` shape — including multipart HTML + plain-text bodies, attachments, and standard RFC 5322 threading & custom headers (`Reply-To`, `Message-Id`, `In-Reply-To`, `References`, and validated custom headers with strict header-name/CRLF injection guards and provider-mapping semantics across SMTP, HTTP API providers, and optional M365 Graph) so future inbound reply threading and attribution/bridge features compose cleanly without changing the core outbound `EmailMessage` contract.
   - Compare compile-time Razor component rendering via `Microsoft.AspNetCore.Components.Web.HtmlRenderer` against typed C# template builders for producing paired HTML + plain-text email bodies outside Blazor circuits, and define how email templates consume explicit recipient locale, culture, calendar, and time-zone preferences alongside task `665` (`kanban/to-do/665-build-typed-english-and-thai-localization-for-time-warp-apps/task.md`).
3. **Decision 3 — Staging / non-production recipient fence default policy:**
   - Determine the fail-closed default when an environment is not explicitly marked for unrestricted production delivery: allowlist-with-pickup/sink capture vs redirect-to-test-mailbox vs explicit rejection, plus telemetry and operator inspection for fenced emails.
4. **Decision 4 — Suppression, bounce, and unsubscribe domain & persistence model:**
   - Design the storage and enforcement boundary (PostgreSQL persistence + `SmokeNoPostgres` fallback) for bounce/complaint suppressions and per-category opt-outs, signed RFC 8058 `List-Unsubscribe-Post` endpoints, provider bounce/complaint webhook verification, and mandatory transactional vs non-transactional email classification.
5. **Decision 5 — Delivery durability, outbox, and announcement / lifecycle email scheduling boundary:**
   - Compare direct resilient dispatch (`Microsoft.Extensions.Http.Resilience`) vs a transactional outbox for single transactional emails, and define the port boundary for handing multi-recipient `/Admin` announcement emails and scheduled lifecycle emails to durable background execution without coupling core mail to a specific job runner.
6. **Decision 6 — Modular a-la-carte NuGet / feature-slice packaging vs in-app host wiring (avoiding `template.json` flag explosion):**
   - Evaluate packaging email as **composable, a-la-carte libraries** (e.g., a core mail abstractions/pipeline package plus optional per-provider adapter packages — such as SMTP, Resend, Postmark, SES, Mailgun, ACS, or M365 Graph — and optional persistence/UI slices added or removed via `PackageReference` and module registration, similar to `source/libraries/timewarp-identity/`, `source/libraries/timewarp-402/`, and `source/libraries/timewarp-modules/`) vs thin in-app host wiring in `source/container-apps/web/platform/mail/`.
   - Explicitly avoid adding new `.template.config/template.json` preprocessor feature flags, whose factorial combinations across `#if` blocks and `dev template-smoke --matrix` become unmanageable.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 726 --routine rfc`):
  - Inventory current `platform/mail`, library packaging (`source/libraries/`), localization (`665`), and Feedback email call sites in an evidence matrix with verified repository paths.
  - Separate objective invariants (CRLF header-injection defense across address, subject, RFC 5322 threading, and custom headers; **zero core-mail dependency on Microsoft 365 / Entra**; avoiding new `.template.config/template.json` feature flags; `SmokeNoPostgres` build compatibility) from Decisions 1–6.
  - Present first-principles options, trade-offs, and an author lean for each decision, evaluating email providers openly on engineering merit without pre-excluding candidates.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 726 --title "..."` with `Lands-with: 726` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Non-email messaging channels (SMS, mobile push notifications, chat/Slack webhooks, voice).
- Inbound email inbox parsing or full customer-support helpdesk ticketing systems.
- Drag-and-drop visual marketing drip-campaign builders.

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `source/container-apps/web/platform/mail/`, `source/libraries/`, `features/feedback/`, and task `665`
- [ ] Separate objective invariants (zero M365 coupling in core mail, CRLF header safety across RFC 5322 threading & custom headers, no new `template.json` flags, `SmokeNoPostgres` parity) from numbered Decisions 1–6 in `rfc/rfc.md`
- [ ] Evaluate delivery providers openly on engineering merit and modular a-la-carte package boundaries in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 726 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing mail implementation: `source/container-apps/web/platform/mail/` (`email-message-application.cs`, `i-email-sender-application.cs`, `development-email-sender-server.cs`, `unconfigured-email-sender-server.cs`, `mail-options-server.cs`, `mail-module-server.cs`).
- Existing composable library packages in this repository: `source/libraries/timewarp-identity/`, `source/libraries/timewarp-402/`, and `source/libraries/timewarp-modules/`.
- Localization coordination: task `665` (`kanban/to-do/665-build-typed-english-and-thai-localization-for-time-warp-apps/task.md`).

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
