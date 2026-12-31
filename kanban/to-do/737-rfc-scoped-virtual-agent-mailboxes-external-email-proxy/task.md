# RFC: Scoped Virtual Agent Mailboxes & External Email Proxy

## Description

Autonomous and human-delegated agents operating within a `timewarp-architecture` application frequently need to correspond with external parties — vendors, counterparties, agencies, or customers — whose only universal interface is email. Handing an LLM or external agent raw SMTP/IMAP credentials or unrestricted mail-sending authority creates severe exfiltration, spam/domain-reputation, and prompt-injection risks. Instead, the application should provide **application-layer virtual agent mailboxes** bound to an agent `PrincipalId` and its human delegation grant, mediated by a policy-enforced outbound proxy and a quarantined inbound event stream.

Today `timewarp-architecture` already models first-class agent principals, human-to-agent delegation grants, DPoP bearer tokens, and HTTP-402 credit ledgers, with no email proxy or virtual mailbox layer:

- **Agent principals & DPoP authentication:** `source/libraries/timewarp-identity/` (`principals/`, `credentials/`, `tokens/`) and `source/container-apps/web/features/identity/` (`add-agent-key/`, `complete-agent-token-issuance/`, `agent-token-authentication-scheme-server.cs`, `get-agent-identity/`).
- **Human-to-agent delegation & scope guards:** `source/container-apps/web/features/agent-links/` (`agent-human-link-domain.cs`, `agent-human-links-model.cs`, `agent-link-delegation-source-application.cs`, `set-agent-human-link-grant/`) and `source/container-apps/web/platform/authorization/delegated-rights-guard-application.cs` (`DelegatedRightsGuard`) + `source/container-apps/web/features/authorization/delegation-rules-contracts.cs`.
- **Metering & credit ledger:** `source/libraries/timewarp-402/` (`ledger/i-credit-ledger.cs`, `gate/payment-gate.cs`) and `source/container-apps/web/platform/payment/`.
- **Mail seam:** `source/container-apps/web/platform/mail/` (being expanded for outbound delivery in RFC `726`), with zero agent-scoped virtual addresses or outbound/inbound policy proxy.

This RFC designs from first principles scoped virtual agent mailboxes and an external email proxy:

1. **Virtual agent email addresses:** Deterministic or provisioned application-managed addresses bound to an agent `PrincipalId` and `AgentHumanLink` delegation context — never exposing raw provider API keys or mailbox credentials to the agent.
2. **Policy-enforced outbound email proxy:** Enforcing `DelegatedRightsGuard` scopes, allowed recipient domains/contacts, human approval gates for first-time or out-of-policy external recipients, rate/volume limits, optional `TimeWarp.402` usage metering, mandatory agent-attribution headers/footers, and an immutable audit log.
3. **Domain reputation isolation:** Dedicated subdomain/sender routing and bounce/complaint circuit breakers so an agent cannot damage primary transactional mail deliverability.
4. **Quarantined inbound event delivery to connected agents:** Delivering sanitized, provenance-tagged inbound email events (building on the Inbound Email RFC) to authorized agents via REST polling, SignalR, or signed webhooks.
5. **Composable a-la-carte library packaging:** Modular NuGet / feature-slice packaging with zero Microsoft 365 / Entra dependency and zero new `.template.config/template.json` boolean flags.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 737 --routine rfc`):

1. **Decision 1 — Virtual mailbox naming, lifecycle, and sender/subdomain isolation model:**
   - Define how virtual addresses are allocated, formatted, and retired (per-agent vs per-delegation-link vs per-workflow addresses on a dedicated agent subdomain, e.g., `<handle>@agents.<domain>`), how display names and RFC 5322 headers disclose agent identity and delegating human/organization, and how agent mail streams isolate reputation from core transactional mail (RFC `726`).
2. **Decision 2 — `agent-links` delegation scopes, `DelegatedRightsGuard` mapping, and outbound approval gates:**
   - Specify how `AgentHumanLink` grants and `DelegatedRightsGuard` (`delegated-rights-guard-application.cs`) authorize email capabilities (read-only draft creation vs allowlisted-contact send vs first-time-recipient human approval queue, attachment/data-exfiltration inspection, and instant revocation when an `AgentHumanLink` is revoked or an account is locked).
3. **Decision 3 — Rate limiting, bounce circuit breakers, and optional `TimeWarp.402` metering:**
   - Design per-agent and per-grant send quotas, automatic suspension on hard-bounce/complaint spikes (integrating with RFC `726` suppression tracking), and how outbound/inbound mailbox operations optionally debit `ICreditLedger` (`source/libraries/timewarp-402/ledger/i-credit-ledger.cs`) or HTTP-402 payment gates for external/pay-per-use agents.
4. **Decision 4 — Quarantined inbound event delivery contract to external and in-app agents:**
   - Compare authenticated REST `[Operation]` inbox cursor polling (over DPoP bearer tokens, respecting task `602`'s REST/OpenAPI execution boundary), SignalR push notifications, and signed outbound webhooks (`platform/web-bot-auth/` RFC 9421 signing) for notifying an agent of arrived replies, including prompt-injection quarantine framing and attachment access via `IBlobStore` (RFC `731`).
5. **Decision 5 — Audit trail, human supervisor visibility, and multi-tenancy alignment:**
   - Define how the delegating human principal (and `/Admin` operators) inspect every queued, approved, sent, blocked, and received message for their linked agents, intervene or revoke mid-thread, and isolate virtual mailboxes across tenants (RFC `729`).
6. **Decision 6 — Modular a-la-carte NuGet / feature-slice packaging (avoiding `template.json` flag explosion):**
   - Evaluate packaging virtual agent mailboxes and the policy proxy as composable, removable libraries/modules (wired via `PackageReference` + `IModule` registration on top of `TimeWarp.Identity`, `TimeWarp.402`, and outbound/inbound mail ports, with zero M365/Entra coupling) vs in-app feature slices — explicitly avoiding new `.template.config/template.json` boolean flags.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 737 --routine rfc`):
  - Ground an evidence matrix in `source/container-apps/web/features/agent-links/`, `platform/authorization/delegated-rights-guard-application.cs`, `features/identity/agent-token-authentication-scheme-server.cs`, `source/libraries/timewarp-identity/`, `source/libraries/timewarp-402/`, `platform/web-bot-auth/`, `platform/mail/`, and RFC `726`.
  - Separate objective invariants (agents never receive raw SMTP/IMAP/provider credentials; every outbound agent email passes `DelegatedRightsGuard`, suppression/fence checks from RFC `726`, and explicit agent-attribution disclosure; preserve task `602` by keeping authenticated agent operations on REST/OpenAPI + DPoP rather than `POST /mcp`; zero M365/Entra coupling; no new `template.json` boolean flags; `SmokeNoPostgres` parity) from Decisions 1–6.
  - Present first-principles options, trade-offs, and an author lean for each decision with vendor-neutral mail provider compatibility.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 737 --title "..."` with `Lands-with: 737` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Provisioning real third-party Microsoft 365 / Google Workspace human groupware seats or calendars for agents.
- Unrestricted open-relay forwarding or anonymous unauthenticated agent email sending.
- Exposing authenticated mailbox send/read tools on `POST /mcp` (settled in task `602`).

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `features/agent-links/`, `DelegatedRightsGuard`, `agent-token-authentication-scheme-server.cs`, `TimeWarp.Identity`, `TimeWarp.402`, and `platform/mail/`
- [ ] Separate objective credential-isolation, delegation-guard, attribution, zero-M365-coupling, and no-new-`template.json`-flag invariants from numbered Decisions 1–6 in `rfc/rfc.md`
- [ ] Specify modular a-la-carte package boundaries and vendor-neutral outbound/inbound mail port composition in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 737 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing delegation & agent auth paths: `source/container-apps/web/features/agent-links/`, `source/container-apps/web/platform/authorization/delegated-rights-guard-application.cs`, `source/container-apps/web/features/identity/agent-token-authentication-scheme-server.cs`, and `source/libraries/timewarp-identity/`.
- Coordinates with RFC `726` (Production Email), the Inbound Email & Async Human-Agent Reply Loop RFC, RFC `729` (Multi-Tenancy), RFC `731` (Shared Blob Storage), and Federated Agent-to-Agent Email.

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
