# RFC: Production Email & Communications (platform/mail)

## Description

Production applications built on `timewarp-architecture` outgrow development-only mail as soon as they deploy: they need rich transactional notifications, workflow alerts, attachments, localization-aware templates, strict non-production recipient fencing so staging and preview deployments never email real external users, bounce/suppression and unsubscribe compliance, and optional administrator announcements or scheduled lifecycle notifications.

Today `timewarp-architecture` ships only a minimal plain-text mail seam under `source/container-apps/web/platform/mail/`:

- `source/container-apps/web/platform/mail/email-message-application.cs` — `EmailMessage(string to, string subject, string body)` with CRLF header-injection guards, plain-text body only, no HTML alternative, no attachments, no `Reply-To`, and no message category/metadata.
- `source/container-apps/web/platform/mail/i-email-sender-application.cs` — `IEmailSender.SendAsync(EmailMessage, CancellationToken)`.
- `source/container-apps/web/platform/mail/development-email-sender-server.cs`, `unconfigured-email-sender-server.cs`, `mail-options-server.cs`, and `mail-module-server.cs` — `.eml` pickup-directory output in development and an unconfigured guard elsewhere, with zero production delivery adapters.
- `source/container-apps/web/features/feedback/feedback-filer-mail-application.cs` (plus feedback status/reply handlers) — currently the sole consumer in the template.

This RFC evaluates from first principles how `platform/mail` should evolve into an idiomatic `.NET 11` / TimeWarp communications subsystem covering:

1. **Rich `EmailMessage` & templating:** HTML + plain-text multipart messages, typed templates renderable outside an interactive Blazor circuit, attachments, `Reply-To`, and message classification (transactional vs suppressible announcement/lifecycle).
2. **Production delivery adapters:** **Microsoft 365 Graph `sendMail`** (evaluating reuse/scoping of Entra credentials configured in `source/container-apps/web/features/identity/entra-authentication-options-application.cs` over raw `HttpClient` without adding a heavy Graph SDK), **SMTP**, and a modern HTTP API provider (evaluating **Resend** vs **Azure Communication Services**; Mailgun is explicitly excluded), alongside the existing `.eml` development pickup sender.
3. **Non-production recipient fencing:** Fail-safe domain/address allowlist fencing so non-production environments cannot accidentally deliver mail to real external recipients.
4. **Suppression, bounce & unsubscribe management:** Hard-bounce/complaint suppression tracking, RFC 8058 one-click `List-Unsubscribe` / preference handling, and pre-send pipeline enforcement.
5. **Optional administrator broadcast announcements & scheduled lifecycle hooks:** Clean boundaries between single-message dispatch and multi-recipient or scheduled waves.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 726 --routine rfc`):

1. **Decision 1 — Provider lineup, credential isolation/reuse, and `MailOptions` configuration shape:**
   - Evaluate the modern HTTP API provider choice alongside M365 Graph `sendMail` and SMTP (**Resend** vs **Azure Communication Services**, or lean typed `HttpClient` adapters for both; Mailgun excluded).
   - Determine how M365 Graph `sendMail` (`POST /v1.0/users/{sender}/sendMail`, `Mail.Send`) reuses vs separates credentials from Entra sign-in / directory sync (task `676`), how secrets bind via configuration / `ProtectedSecret`, and how `/Admin` surfaces mail readiness and diagnostics.
2. **Decision 2 — Rich `EmailMessage` and template rendering model (coordinating with task `665` localization):**
   - Compare compile-time Razor component rendering via `Microsoft.AspNetCore.Components.Web.HtmlRenderer` against typed C# template builders for producing paired HTML + plain-text bodies outside Blazor circuits.
   - Define how templates consume explicit recipient locale, culture, calendar, and time-zone preferences so they compose cleanly with task `665` (`kanban/to-do/665-build-typed-english-and-thai-localization-for-time-warp-apps/task.md`).
3. **Decision 3 — Staging / non-production recipient fence default policy:**
   - Determine the fail-closed default when an environment is not explicitly marked for unrestricted production delivery: allowlist-with-pickup/sink capture vs redirect-to-test-mailbox vs explicit rejection, plus telemetry and operator inspection for fenced messages.
4. **Decision 4 — Suppression, bounce, and unsubscribe domain & persistence model:**
   - Design the storage and enforcement boundary (PostgreSQL persistence + `SmokeNoPostgres` fallback) for bounce/complaint suppressions and per-category opt-outs, signed RFC 8058 `List-Unsubscribe-Post` endpoints, provider webhook verification, and mandatory transactional vs non-transactional message classification.
5. **Decision 5 — Delivery durability, outbox, and broadcast / lifecycle scheduling boundary:**
   - Compare direct resilient dispatch (`Microsoft.Extensions.Http.Resilience`) vs a transactional outbox for single transactional emails, and define the port boundary for handing multi-recipient `/Admin` announcements and scheduled lifecycle notifications to durable background execution without coupling core `platform/mail` to a specific job runner.
6. **Decision 6 — Template packaging and opt-in flag boundaries:**
   - Decide whether production mail adapters, suppression persistence, and `/Admin` announcement screens belong in baseline `platform/mail` (with `#if postgres` persistence boundaries) or behind a `.template.config/template.json` feature symbol.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 726 --routine rfc`):
  - Inventory current mail, Entra HTTP, localization, and Feedback call sites in an evidence matrix with verified repository paths.
  - Separate objective invariants (CRLF header-injection defense, no Mailgun, no heavy Graph SDK dependency, `SmokeNoPostgres` build compatibility) from Decisions 1–6.
  - Present first-principles options, trade-offs, and an author lean for each decision.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 726 --title "..."` with `Lands-with: 726` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Mailgun integration (explicitly excluded).
- Inbound email parsing or full customer-support helpdesk ticketing.
- Non-email channels (SMS, mobile push, chat webhooks).
- Drag-and-drop visual marketing drip-campaign builders.

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `source/container-apps/web/platform/mail/`, `features/feedback/`, `features/identity/`, and `.template.config/template.json`
- [ ] Separate objective invariants from numbered Decisions 1–6 with first-principles options, trade-offs, and author leans in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 726 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing mail implementation: `source/container-apps/web/platform/mail/` (`email-message-application.cs`, `i-email-sender-application.cs`, `development-email-sender-server.cs`, `unconfigured-email-sender-server.cs`, `mail-options-server.cs`, `mail-module-server.cs`).
- Existing raw-HTTP Microsoft Graph precedent: task `676` (`kanban/done/676-research-optional-entra-profile-sync-for-generated-apps/task.md`) and `source/container-apps/web/features/identity/`.
- Localization coordination: task `665` (`kanban/to-do/665-build-typed-english-and-thai-localization-for-time-warp-apps/task.md`).

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
