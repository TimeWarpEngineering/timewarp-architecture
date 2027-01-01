# RFC: Inbound Email & Async Human-Agent Reply Loop

## Description

Production applications built on `timewarp-architecture` increasingly orchestrate multi-step workflows and agent-assisted tasks that require asynchronous human review, clarification, or sign-off while operators are away from the browser. When an application sends an outbound notification or approval request (building on RFC `726`'s outbound `EmailMessage` and RFC 5322 threading headers), allowing a verified human recipient to simply reply to that email ("Reply-to-Approve" or "Reply-to-Steer") closes the human-in-the-loop workflow without forcing a context switch — provided sender authenticity is cryptographically verified and untrusted email content is strictly quarantined against prompt injection.

Today `timewarp-architecture` has no inbound email ingestion, reply-routing, or email-to-workflow bridge:

- **Outbound-only mail baseline:** `source/container-apps/web/platform/mail/` (`email-message-application.cs`, `i-email-sender-application.cs`, `development-email-sender-server.cs`, `mail-module-server.cs`) handles outbound dispatch only, with RFC `726` (`kanban/in-progress/726-rfc-production-email/rfc/rfc.md`) scoping rich outbound email and standard RFC 5322 threading headers (`Message-Id`, `In-Reply-To`, `References`, `Reply-To`, and validated custom headers).
- **Identity & authorization:** `source/libraries/timewarp-identity/`, `source/container-apps/web/features/identity/`, and `source/container-apps/web/platform/authorization/delegated-rights-guard-application.cs` authenticate interactive browser sessions and DPoP agent tokens, with zero inbound-email sender-to-principal verification or signed reply-token model.
- **Agent & workflow surfaces:** `source/container-apps/web/features/agent-chat/`, `source/container-apps/web/features/agent-links/`, and `source/container-apps/web/features/feedback/` currently require in-app browser or authenticated REST API calls to reply, approve, or steer.

This RFC designs from first principles a provider-agnostic inbound email ingestion and asynchronous human-agent reply loop:

1. **Provider-agnostic inbound email webhook ingestion port:** Normalized inbound message envelope (headers, stripped reply text vs quoted history, attachments, authentication results) decoupled from any single mail vendor and maintaining **zero dependency on Microsoft 365 / Entra**.
2. **Thread correlation & signed subaddressing:** Deterministic routing connecting RFC `726`'s outbound `Message-Id` / `Reply-To` headers (`reply+<token>@...`) and inbound `In-Reply-To` / `References` back to a specific workflow, approval request, or conversation thread.
3. **Cryptographic sender verification:** Multi-factor verification combining inbound provider webhook signatures, upstream SPF/DKIM/DMARC verdicts, signed single-purpose or time-bounded reply tokens, and known principal email binding.
4. **Prompt-injection quarantine & approval-gate semantics:** Treating every inbound email body, subject, and attachment as untrusted external input — separating deterministic structured actions (e.g., signed approval/denial confirmation) from free-text steering passed to an LLM under strict capability fences.
5. **Composable a-la-carte library packaging:** Modular NuGet / feature-slice packaging without adding new `.template.config/template.json` boolean flags.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 736 --routine rfc`):

1. **Decision 1 — Inbound provider evaluation and normalized ingestion contract**
   - Compare webhook delivery with an optional adapter that reads an existing mailbox. Decide how both can supply the same envelope and trustworthy provenance without requiring M365 or Entra in the core. Use CrunchIt's month-end scan as the example. See `source/container-apps/web/features/clients/scan-me-close-emails/` and `month-end-close-stage-contracts.cs` in CrunchIt. The mock currently only records the last scan.
   - Evaluate inbound email webhook/routing providers openly on technical merit — including **Postmark**, **Resend**, **Amazon SES** (SNS/S3), **Mailgun**, **Cloudflare Email Routing** Workers, **Azure Communication Services**, and local development `.eml`/HTTP simulation — across webhook signature verification, raw MIME vs parsed JSON fidelity, SPF/DKIM/DMARC header reporting, attachment handling, `.NET 11` / AOT cleanliness, and zero M365/Entra coupling.
2. **Decision 2 — Signed thread-token, subaddressing, and RFC 5322 correlation scheme:**
   - Design how outbound messages minted via RFC `726` encode tamper-evident correlation state across `Reply-To` subaddressing (`+` token), `Message-Id`, `In-Reply-To`, and `References` (evaluating HMAC/AEAD token payloads, replay/expiry bounds, recipient-principal binding, and stripping quoted reply chains / mobile signatures reliably).
3. **Decision 3 — Cryptographic sender-binding and DKIM/DMARC trust policy:**
   - Define the required trust threshold before attributing an inbound reply to an authenticated `PrincipalId` (requiring passing DMARC/DKIM alignment + verified webhook signature + valid recipient-bound reply token vs fallback magic-link confirmation in the browser for high-impact actions, preventing `From:` spoofing and forwarded-email token leakage).
4. **Decision 4 — Untrusted-content prompt-injection quarantine and approval-gate semantics:**
   - Establish the security boundary when inbound email text reaches an agent or workflow: separating deterministic command parsing / signed action links from free-text LLM steering, stripping hidden HTML/CSS prompt-injection payloads, and requiring explicit in-app or out-of-band confirmation before executing state-mutating operations outside pre-authorized bounds.
5. **Decision 5 — Durable ingestion, idempotency, attachment handoff, and retry boundary:**
   - Define how a scheduled mailbox scan (RFC `728`) checkpoints its cursor, resumes after interruption and avoids duplicate deliveries when a message also arrives by webhook. Identify the point at which attachment storage (RFC `731`) is durable enough to advance the cursor.
   - Specify how webhook deliveries are deduplicated (provider event ID / `Message-Id`), acknowledged quickly within webhook timeouts, persisted (`#if postgres` + `SmokeNoPostgres` fallback), integrated with shared blob storage (RFC `731`) and durable background jobs (RFC `728`), and audited.
6. **Decision 6 — Modular a-la-carte NuGet / feature-slice packaging (avoiding `template.json` flag explosion):**
   - Evaluate packaging inbound email normalization, reply-token cryptography, quarantine filters, and per-provider webhook adapters as composable, removable libraries/modules (added via `PackageReference` + `IModule` registration alongside `source/libraries/timewarp-identity/`, `source/libraries/timewarp-402/`, and `source/libraries/timewarp-modules/`) vs host-level wiring — explicitly avoiding new `.template.config/template.json` boolean flags.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 736 --routine rfc`):
  - Ground an evidence matrix in `source/container-apps/web/platform/mail/`, `source/libraries/timewarp-identity/`, `source/libraries/timewarp-modules/`, `features/agent-links/`, `platform/authorization/delegated-rights-guard-application.cs`, `features/feedback/`, and RFC `726`.
  - Separate objective security invariants (never trust raw `From:` headers without cryptographic webhook + DKIM/DMARC + bound token verification; treat all inbound email text/attachments as untrusted input subject to prompt-injection quarantine; zero core dependency on Microsoft 365 / Entra; no new `.template.config/template.json` boolean flags; `SmokeNoPostgres` build parity) from Decisions 1–6.
  - Present first-principles options, trade-offs, and an author lean for each decision with open merit-based provider evaluation.
  - Collect independent ballots from different models, including one adversarial review. Record each model and session under `## Reviewer opinions`, re-verify falsifiable claims against the codebase and RFC standards, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 736 --title "..."` with `Lands-with: 736` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Building a general-purpose IMAP/POP3 webmail client or full customer-support helpdesk ticketing suite.
- Non-email messaging transports (SMS, WhatsApp, Slack, voice).
- Unauthenticated public inbound email execution (unverified senders cannot trigger agent compute or mutations).

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `platform/mail/`, RFC `726`, `source/libraries/`, `features/agent-links/`, and `platform/authorization/`
- [ ] Separate objective sender-authentication, prompt-injection quarantine, zero-M365-coupling, and no-new-`template.json`-flag invariants from numbered Decisions 1–6 in `rfc/rfc.md`
- [ ] Walk through an interrupted scan and replay using synthetic messages tagged `[PRE CLOSE]`, `[P&L READY]`, `[Sales Tax Complete]` and `[FINAL MONTH END REPORTS]`. Keep tag parsing, client and month matching, and stage changes in CrunchIt. A subject tag alone must never authorize a change.
- [ ] Evaluate inbound email webhook providers openly on technical merit and specify modular a-la-carte package boundaries in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 736 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Coordinates directly with outbound RFC `726` (`kanban/in-progress/726-rfc-production-email/rfc/rfc.md`, which defines RFC 5322 `Reply-To`, `Message-Id`, `In-Reply-To`, `References`, and custom headers on `EmailMessage`), RFC `728` (Durable Background Jobs), RFC `731` (Shared Blob Storage for inbound attachments), and RFC `732` (Ask AI & Agent Platform Upgrades).
- Also serves as the inbound transport foundation for Scoped Virtual Agent Mailboxes, Durable In-App Human + Multi-Agent Threads (offline email reply bridge), and Federated Agent-to-Agent Email.

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
