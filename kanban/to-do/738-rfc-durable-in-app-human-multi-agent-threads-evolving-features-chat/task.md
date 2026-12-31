# RFC: Durable In-App Human + Multi-Agent Threads (Evolving features/chat)

## Description

Collaborative workflows in `timewarp-architecture` applications often involve multiple human teammates, the in-app Ask AI assistant, and one or more external DPoP-authenticated specialist agents discussing, reviewing, and approving work anchored to a concrete domain record (or working together in a shared inbox/channel).

Today `timewarp-architecture` ships two disconnected, ephemeral conversation surfaces:

- **Ephemeral SignalR demo chat (`features/chat`):** `source/container-apps/web/features/chat/` (`chat-hub-server.cs`, `chat-hub-service-server.cs`, `chat-hub-constants-contracts.cs`, `send-message/`, `receive-message/`, `signal-r-result-contracts.cs`) and `source/container-apps/web/projects/web-spa/features/chat/` (`chat-state/`, `pages/ChatPage.razor`) implement an unpersisted broadcast echo/demo slice with no thread identity, no persistence, no authorization/entity anchoring, and no agent participation.
- **Single-user browser-modal Ask AI (`modals/agent-ask` & `features/agent-chat`):** `source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/` (`AgentAsk.razor`, `AskReferencePicker.razor`) and `source/container-apps/web/features/agent-chat/` serve 1:1 interactive human-to-assistant sessions (with RFC `732` scoping streaming, usage ledgers, prompt caching, RAG, claim verification, and evals for that inference runtime).
- **Authenticated external agents (`features/agent-links` & DPoP):** `source/container-apps/web/features/agent-links/` (`agent-human-link-domain.cs`, `agent-link-delegation-source-application.cs`) and `source/container-apps/web/features/identity/agent-token-authentication-scheme-server.cs` authenticate external agents with human-delegated scopes, but give those agents no shared real-time or durable conversation thread to post findings, respond to `@mentions`, or request human approvals alongside teammates.

This RFC designs from first principles how `features/chat` evolves (or is replaced by a composable library/slice) into **durable, entity-anchored human + multi-agent threads**:

1. **Durable multi-participant threads & inbox:** Persistent threads, typed messages, attachments, read/unread state, and participant rosters supporting humans, built-in Ask AI, and external DPoP-authenticated agents (`PrincipalId` + `AgentHumanLink` attribution).
2. **Slice-isolated entity anchoring:** Attaching threads to arbitrary domain resources (reusing `[ReferenceableResource]` metadata from `source/analyzers/timewarp-architecture-attributes/referenceable-resource-attribute.cs`) without violating `TWA0009` cross-slice reference rules.
3. **Real-time SignalR + REST/DPoP multi-agent protocol & `@mention` dispatch:** Letting humans and connected external agents participate over SignalR and REST/OpenAPI + DPoP (preserving task `602`'s `/mcp` anonymous-only boundary) with loop/storm prevention when multiple agents share a thread.
4. **Inline approval cards & clean boundary with RFC `732`:** Structured proposed-action / approval cards inside threads, keeping thread storage and multi-party coordination cleanly decoupled from RFC `732`'s LLM inference/relay pipeline.
5. **Optional offline email notification & reply bridge:** Connecting missed thread `@mentions` and approval cards to RFC `726` outbound email and the Inbound Email reply loop, packaged as composable a-la-carte modules with zero new `.template.config/template.json` boolean flags.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 738 --routine rfc`):

1. **Decision 1 — Durable thread, participant, and message domain model (aligned with RFC `724`):**
   - Design the aggregate and persistence model (Ramani / `TimeWarpDomain` ownership & deletion semantics per settled RFC `724`, PostgreSQL schema, optimistic concurrency/ordering cursors, `TimeWarp.State` client store synchronization, and `SmokeNoPostgres` in-memory behavior) covering thread rosters, human vs delegated-agent authorship attribution, structured blocks, and attachment references (`IBlobStore`, RFC `731`).
2. **Decision 2 — Entity-anchoring and authorization model under `TWA0009` slice isolation:**
   - Determine how a thread anchors to an entity owned by any product slice (evaluating `[ReferenceableResource]` typed resource URIs/keys + compile-time generated permission-resolver ports vs explicit thread-acl synchronization) so viewing or posting in an entity's thread strictly enforces the owning slice's authorization, View-As read-only guard (RFC `730`), and tenant isolation (RFC `729`) without cross-slice project coupling.
3. **Decision 3 — Real-time SignalR + REST/DPoP protocol for external agents and multi-agent `@mention` turn control:**
   - Compare DPoP-authenticated SignalR connections vs REST `[Operation]` posting/cursor streaming + webhook wakes for external agents (`agent-token-authentication-scheme-server.cs`, respecting task `602`), and define `@mention` addressing, turn budgets, and anti-ping-pong circuit breakers when two or more agents participate in the same thread.
4. **Decision 4 — Architectural boundary with RFC `732` (Ask AI inference runtime) and inline approval cards:**
   - Define the clean separation of concerns between `732` (LLM relay streaming, token/spend ledger, prompt caching, RAG, verification, and 1:1 `AgentAsk` modal) and shared durable threads (how invoking `@assistant` in a shared thread delegates a bounded inference turn to `732`'s chat pipeline without coupling thread persistence to `732`, and how structured human-approval cards bind to `DelegatedRightsGuard` / `[Operation]` commands).
5. **Decision 5 — Optional offline email digest & reply-bridge seam:**
   - Specify the event/port seam connecting unread thread `@mentions` and pending approval cards to outbound email (RFC `726`, carrying RFC 5322 `Message-Id`/`References` headers) and ingesting verified human email replies back into the thread via the Inbound Email RFC — keeping core threads completely independent of email when mail adapters are not installed.
6. **Decision 6 — Fate of demo `features/chat` and a-la-carte library/slice packaging (avoiding `template.json` flag explosion):**
   - Decide whether the current unpersisted `features/chat` demo slice is retired, upgraded in place as a minimal reference over a composable `TimeWarp.Threads` / messaging library, or extracted into a-la-carte NuGet / feature-slice packages (`PackageReference` + `IModule` registration alongside `source/libraries/timewarp-identity/`, `source/libraries/timewarp-402/`, and `source/libraries/timewarp-modules/`) — explicitly avoiding new `.template.config/template.json` boolean flags.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 738 --routine rfc`):
  - Ground an evidence matrix in `source/container-apps/web/features/chat/`, `projects/web-spa/features/chat/`, `features/agent-links/`, `features/identity/agent-token-authentication-scheme-server.cs`, `platform/authorization/delegated-rights-guard-application.cs`, `source/analyzers/*referenceable-resource*`, `source/libraries/`, settled RFC `724`, and RFC `732`.
  - Separate objective invariants (`TWA0009` slice isolation; preserve task `602` REST/OpenAPI + DPoP agent boundary; explicit human vs delegated-agent message attribution; mandatory multi-agent loop circuit breaker; View-As read-only enforcement; zero M365/Entra coupling; no new `template.json` boolean flags; `SmokeNoPostgres` parity) from Decisions 1–6.
  - Present first-principles options, trade-offs, and an author lean for each decision.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 738 --title "..."` with `Lands-with: 738` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Audio/video calling, WebRTC screen sharing, or consumer social-network federation (ActivityPub/Matrix).
- Merging LLM inference internals (token streaming, prompt caching, RAG, eval harnesses — owned by RFC `732`) into the thread storage model.
- Exposing authenticated thread mutation tools on `POST /mcp` (settled in task `602`).

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `features/chat/` (server & `web-spa`), `features/agent-links/`, `[ReferenceableResource]`, `DelegatedRightsGuard`, settled RFC `724`, and RFC `732`
- [ ] Separate objective slice-isolation, attribution, anti-loop, zero-M365-coupling, and no-new-`template.json`-flag invariants from numbered Decisions 1–6 in `rfc/rfc.md`
- [ ] Define the clean integration boundary with RFC `732` (Ask AI) and optional email bridge ports (RFC `726` + Inbound Email RFC) plus modular a-la-carte packaging in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 738 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing SignalR chat slice: `source/container-apps/web/features/chat/` and `source/container-apps/web/projects/web-spa/features/chat/`.
- Coordinates with RFC `732` (Ask AI & Agent Platform Upgrades), RFC `726` (Production Email), the Inbound Email & Async Human-Agent Reply Loop RFC, RFC `733` (`[ReferenceableResource]` evolution in Unified Live Search), RFC `729` (Multi-Tenancy), RFC `730` (Read-Only View As), and RFC `731` (Shared Blob Storage).

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
