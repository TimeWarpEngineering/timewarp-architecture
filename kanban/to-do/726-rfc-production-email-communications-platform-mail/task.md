# RFC: Production Email & Communications (platform/mail)

## Description

TimeWarp applications such as TimeWarp Financial and `billpark88/crunchit-100` outgrow development-only mail immediately once deployed: they need transactional notifications, account/workflow alerts, attachments, localization-aware templates, strict non-production recipient fencing so staging environments never email real customers, bounce/unsubscribe compliance, and optional administrator announcements.

Today `timewarp-architecture` ships only a minimal plain-text mail seam under `source/container-apps/web/platform/mail/`:

- `source/container-apps/web/platform/mail/email-message-application.cs` — `EmailMessage(string to, string subject, string body)` with CRLF header-injection guards, plain-text body only, no HTML alternative, no attachments, no `Reply-To`, and no sender/category metadata.
- `source/container-apps/web/platform/mail/i-email-sender-application.cs` — `IEmailSender.SendAsync(EmailMessage, CancellationToken)`.
- `source/container-apps/web/platform/mail/development-email-sender-server.cs`, `unconfigured-email-sender-server.cs`, `mail-options-server.cs`, and `mail-module-server.cs` — `.eml` pickup-directory output in development and an unconfigured guard elsewhere, with zero production delivery adapters.
- `source/container-apps/web/features/feedback/feedback-filer-mail-application.cs` (plus feedback status/reply handlers) — currently the sole consumer in the template.

This RFC defines the architecture for upgrading `platform/mail` into a production-ready communications subsystem covering:

1. **Rich `EmailMessage` & templating:** HTML + plain-text multipart bodies, typed templates renderable outside a Blazor circuit, attachments, `Reply-To`, and message classification (transactional vs broadcast/lifecycle).
2. **Production adapters:** **Microsoft 365 Graph `sendMail`** (reusing Entra app credentials configured via `source/container-apps/web/features/identity/entra-authentication-options-application.cs` over raw HTTP with `HttpClient`, adding no Graph SDK), **SMTP**, and one modern HTTP API provider (**Resend** or **Azure Communication Services**; **explicitly NOT Mailgun**), alongside the existing `.eml` development pickup sender.
3. **Staging domain allowlist fencing:** Fail-safe non-production recipient fencing so staging, preview, and test environments never deliver email to real external addresses.
4. **Suppression, bounce & unsubscribe management:** Hard-bounce/complaint suppression list, RFC 8058 one-click `List-Unsubscribe` / preference management for non-transactional mail, and pre-send filtering.
5. **Optional admin broadcast announcements & scheduled lifecycle notifications:** Reusable patterns for administrator announcements and scheduled lifecycle reminders.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 726 --routine rfc`):

1. **Decision 1 — Provider lineup, credential reuse, and `MailOptions` configuration shape:**
   - Choose the third first-class HTTP API adapter alongside M365 Graph `sendMail` and SMTP (**Resend** vs **Azure Communication Services**, or supporting both over raw typed `HttpClient` without heavy SDK dependencies; Mailgun is explicitly excluded).
   - Define how M365 Graph `sendMail` (`POST /v1.0/users/{sender}/sendMail`) reuses vs isolates Entra credentials (`Mail.Send` application permission and sender mailbox scoping vs `User.Read.All` from task `676`), how secrets integrate with configuration / `ProtectedSecret`, and how `/Admin` exposes provider readiness/test-send diagnostics.
2. **Decision 2 — Template rendering approach and coordination with task `665` (i18n):**
   - Evaluate compile-time Razor component rendering via `Microsoft.AspNetCore.Components.Web.HtmlRenderer` vs lightweight typed C# layout/string builders for HTML + plain-text generation outside Blazor interactive circuits.
   - Define how templates accept explicit recipient language/culture/time-zone preferences so they compose directly with task `665` (`kanban/to-do/665-build-typed-english-and-thai-localization-for-time-warp-apps/task.md`).
3. **Decision 3 — Staging / non-production recipient fence default policy:**
   - Decide the fail-closed default when an environment is not explicitly marked production-unrestricted: allowed-domain / allowed-address fencing with sink/pickup capture vs redirect-to-test-inbox vs hard rejection, plus structured audit/telemetry visibility so blocked staging sends are easy to inspect in tests and staging smoke runs.
4. **Decision 4 — Suppression, bounce, and unsubscribe storage & enforcement model:**
   - Define the domain model and persistence boundary (Postgres tables + non-Postgres `SmokeNoPostgres` fallback) for bounce/complaint suppressions and per-category unsubscribe state, signed one-click `List-Unsubscribe-Post` (RFC 8058) endpoints, provider bounce-webhook signature verification, and mandatory transactional vs suppressible marketing/lifecycle classification on `EmailMessage`.
5. **Decision 5 — Outbox / background-job boundary for broadcasts and lifecycle notifications:**
   - Decide whether single transactional sends stay direct behind `IEmailSender` (with `Microsoft.Extensions.Http.Resilience` retries) or route through a transactional outbox, and how multi-recipient `/Admin` broadcast announcements and scheduled lifecycle notifications hand off to durable background jobs without coupling `platform/mail` core to a specific scheduler.
6. **Decision 6 — Opt-in template flag vs layered built-in `platform/mail`:**
   - Decide whether production mail providers, suppression tables, and `/Admin` broadcast UI are gated by a new `.template.config/template.json` feature symbol (e.g., `mail` or `broadcasts`) or ship as lightweight zero-SDK `platform/mail` adapters with Postgres-conditional persistence (`#if postgres`).

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 726 --routine rfc`):
  - Inventory current mail, Entra Graph HTTP, and Feedback email call sites in an evidence matrix with verified repository paths.
  - Separate objective requirements/invariants (CRLF header-injection defense, no Mailgun, no Microsoft Graph NuGet SDK bloat, non-Postgres build compatibility) from Decisions 1–6.
  - Present concrete options, trade-offs, and an author lean for each decision.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify all falsifiable code claims, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill documentation, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 726 --title "..."` with `Lands-with: 726` for multi-slice product implementation — never a standalone "Apply RFC resolutions" task).
- Record ballot outcomes, any explicit deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Mailgun integration (explicitly excluded).
- Inbound email parsing / full customer-support helpdesk inbox ticketing.
- Non-email channels (SMS, push notifications, WhatsApp, Slack webhooks).
- Drag-and-drop visual marketing campaign/drip editors.

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `source/container-apps/web/platform/mail/`, `features/feedback/`, `features/identity/`, and `.template.config/template.json`
- [ ] Separate objective invariants from numbered Decisions 1–6 with options, trade-offs, and author leans in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 726 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing mail implementation: `source/container-apps/web/platform/mail/` (`email-message-application.cs`, `i-email-sender-application.cs`, `development-email-sender-server.cs`, `unconfigured-email-sender-server.cs`, `mail-options-server.cs`, `mail-module-server.cs`).
- Existing raw-HTTP Microsoft Graph precedent (no Graph SDK): task `676` (`kanban/done/676-research-optional-entra-profile-sync-for-generated-apps/task.md`) and `source/container-apps/web/features/identity/`.
- Localization coordination: task `665` (`kanban/to-do/665-build-typed-english-and-thai-localization-for-time-warp-apps/task.md`) explicitly calls for rendering typed messages with recipient preferences for email outside Blazor.

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
