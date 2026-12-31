# RFC: Federated Agent-to-Agent Email with Protocol Upgrade

## Description

Email is the only universally addressable, decentralized messaging network linking organizations that have no pre-existing API integration. When an agent acting on behalf of one organization contacts an external address (`vendor@example.com`), it rarely knows in advance whether the recipient is a human reading a traditional inbox or another agent-capable application. Embedding a cryptographically signed, machine-verifiable discovery envelope inside an ordinary human-readable email enables **graceful federated agent-to-agent bootstrap**: human or legacy recipients read a normal email, while an agentic `timewarp-architecture` receiver verifies the sender domain's cryptographic identity via `/.well-known/` discovery and upgrades subsequent interaction directly to authenticated HTTP REST/OpenAPI + DPoP (and optional `TimeWarp.402` settlement).

Today `timewarp-architecture` already ships almost every HTTP-side building block for cross-organization agent discovery, cryptographic bot verification, DPoP identity, and HTTP-402 payments — lacking only the federated email bootstrap and protocol-upgrade bridge:

- **RFC 9421 request signing & JWKS directory (`platform/web-bot-auth`):** `source/container-apps/web/platform/web-bot-auth/` (`web-bot-auth-directory-server.cs`, `web-bot-auth-key-server.cs`, `web-bot-auth-signature-server.cs`, `web-bot-auth-signing-handler-server.cs`, `web-bot-auth-options-server.cs`) publishes public signing keys and signs/verifies bot identity.
- **Well-known API & AI discovery (`platform/agent-discovery`):** `source/container-apps/web/platform/agent-discovery/` (`api-catalog-server.cs` for `/.well-known/api-catalog` RFC 9727, `ai-catalog-server.cs` for `/.well-known/ai-catalog.json`, `agent-discovery-endpoints-server.cs`, `mcp-server-card-server.cs`, `time-warp-identity-skill-server.cs`).
- **Agent key ceremony & DPoP bearer tokens:** `source/libraries/timewarp-identity/` and `source/container-apps/web/features/identity/` (`agent-key-registration-ceremony-application.cs`, `agent-token-authentication-scheme-server.cs`).
- **HTTP-402 / x402 / MPP payments:** `source/libraries/timewarp-402/` (`gate/payment-gate.cs`, `ledger/i-credit-ledger.cs`) and `source/container-apps/web/platform/payment/`.

This RFC designs from first principles federated agent-to-agent email discovery and HTTP protocol upgrade:

1. **Dual-mode human-readable + signed discovery email envelope:** Standard readable multipart email (sent via RFC `726`'s `EmailMessage`) carrying a compact, canonical signed discovery descriptor pointing to the sender origin's `/.well-known/web-bot-auth`, `/.well-known/api-catalog`, and `/.well-known/ai-catalog.json` endpoints.
2. **Domain-bound cryptographic verification:** Binding email domain authenticity (DKIM/DMARC alignment) with the sender origin's HTTPS `/.well-known/web-bot-auth` JWKS keys so a third party cannot forge an upgrade claim for a domain it does not control.
3. **Direct protocol upgrade to HTTP REST/OpenAPI + DPoP (and optional `TimeWarp.402`):** Upgrading verified agent-to-agent exchanges from high-latency email to low-latency authenticated HTTP (strictly preserving task `602`'s rule that `POST /mcp` is anonymous discovery only while authenticated execution uses REST/OpenAPI + DPoP), with graceful fallback to normal email threads when the peer is human or declines upgrade.
4. **Cold-contact anti-spam, postage, and quarantine controls:** Protecting receiving applications from unsolicited federated agent spam via quarantine policies, domain allowlists/reputation, or optional `TimeWarp.402` micro-postage challenges.
5. **Composable a-la-carte library packaging:** Modular NuGet / feature-slice packaging with zero Microsoft 365 / Entra coupling and zero new `.template.config/template.json` boolean flags.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 739 --routine rfc`):

1. **Decision 1 — Signed discovery envelope representation and email survivor resilience:**
   - Compare RFC 5322 custom headers (e.g., JWS-detached or structured fields via RFC `726`), a dedicated `application/agent-discovery+jws` MIME part/attachment, or both across intermediate MTA survival (header folding/stripping, body re-encoding by commercial gateways), human inbox cleanliness, and canonical signing simplicity.
2. **Decision 2 — Domain trust binding, key discovery, and replay protection:**
   - Define the exact cryptographic verification chain linking the email's `From:` / DKIM `d=` domain to the HTTPS origin serving `/.well-known/web-bot-auth` (`web-bot-auth-directory-server.cs` JWKS), including cross-domain delegation (when mail domain differs from API host via DNS TXT or `/.well-known/` pointer), timestamp/nonce replay windows, and key rotation.
3. **Decision 3 — Protocol-upgrade handshake to REST/OpenAPI + DPoP and correlation continuity:**
   - Specify the upgrade ceremony once the receiver verifies the signed email envelope: how the receiver discovers the peer's `api-catalog` / `ai-catalog.json` / `timewarp-identity` ceremony, establishes mutual identity (RFC 9421 signed callback + DPoP token or scoped bilateral link, keeping `POST /mcp` anonymous discovery only per task `602`), and links the upgraded HTTP session back to the originating RFC 5322 `Message-Id` for unified audit history.
4. **Decision 4 — Cold-contact abuse defense, human consent, and optional `TimeWarp.402` postage:**
   - Design receiver admission policies for unknown external agent domains: quarantine-for-human-approval vs pre-trusted partner domain lists vs optional HTTP 402 (`TimeWarp.402` x402/Lightning) refundable/anti-spam postage challenge on the upgrade endpoint before allocating agent compute or alerting a human principal.
5. **Decision 5 — Graceful degradation and mid-conversation fallback:**
   - Define deterministic fallback behavior when an external recipient ignores the discovery envelope (continuing as a normal human email thread via Scoped Virtual Agent Mailboxes / Inbound Email RFC) or when an upgraded HTTP peer becomes unreachable or revokes upgrade credentials.
6. **Decision 6 — Modular a-la-carte NuGet / feature-slice packaging (avoiding `template.json` flag explosion):**
   - Evaluate packaging the federated email envelope signer/verifier and protocol-upgrade handshake as a composable, optional library/module (`PackageReference` + `IModule` registration composing `platform/web-bot-auth/`, `platform/agent-discovery/`, `TimeWarp.Identity`, `TimeWarp.402`, and outbound/inbound mail ports, with zero M365/Entra dependency) — explicitly avoiding new `.template.config/template.json` boolean flags.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 739 --routine rfc`):
  - Ground an evidence matrix in `source/container-apps/web/platform/web-bot-auth/`, `platform/agent-discovery/` (`api-catalog-server.cs`, `ai-catalog-server.cs`, `mcp-endpoint-server.cs`, `time-warp-identity-skill-server.cs`), `features/identity/agent-key-registration-ceremony-application.cs`, `agent-token-authentication-scheme-server.cs`, `features/agent-links/`, `source/libraries/timewarp-identity/`, `source/libraries/timewarp-402/`, and RFC `726`.
  - Separate objective invariants (never auto-upgrade or trust an envelope without both email-domain authentication and HTTPS `/.well-known/` key binding; preserve task `602` so upgraded authenticated calls use REST/OpenAPI + DPoP, never `POST /mcp`; untrusted cold-contact payloads remain quarantined from LLM/mutation execution until admission policy passes; zero M365/Entra coupling; no new `template.json` boolean flags; `SmokeNoPostgres` parity) from Decisions 1–6.
  - Present first-principles options, trade-offs, and an author lean for each decision with vendor-neutral mail transport compatibility.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase and RFC 9421 / RFC 9727 / DPoP specs, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 739 --title "..."` with `Lands-with: 739` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Inventing a proprietary non-HTTP/non-email transport protocol or custom blockchain identity registry (use standard DNS/HTTPS `/.well-known/`, RFC 9421, RFC 9727, DPoP, and `TimeWarp.402`).
- Automatic unapproved granting of internal tenant data-mutation permissions to unknown external organizations upon handshake.
- Exposing authenticated cross-org execution over `POST /mcp` (settled in task `602`).

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `platform/web-bot-auth/`, `platform/agent-discovery/`, `TimeWarp.Identity`, `TimeWarp.402`, and RFC `726`
- [ ] Separate objective domain-binding, quarantine, task-`602` REST/DPoP, zero-M365-coupling, and no-new-`template.json`-flag invariants from numbered Decisions 1–6 in `rfc/rfc.md`
- [ ] Specify MTA-resilient envelope signing, protocol-upgrade handshake flow, and modular a-la-carte package boundaries in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 739 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing cryptographic bot auth & discovery paths: `source/container-apps/web/platform/web-bot-auth/` and `source/container-apps/web/platform/agent-discovery/`.
- Existing identity & payment libraries: `source/libraries/timewarp-identity/` and `source/libraries/timewarp-402/`.
- Coordinates with RFC `726` (Production Email — RFC 5322 & custom headers), the Inbound Email & Async Human-Agent Reply Loop RFC, and the Scoped Virtual Agent Mailboxes & External Email Proxy RFC.

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
