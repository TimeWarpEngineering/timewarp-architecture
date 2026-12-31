# RFC: Ask AI & Agent Platform Upgrades (Streaming, Usage/Budget Ledger, RAG, Verification & Evals)

## Description

`timewarp-architecture` treats in-app Ask AI and authenticated agent interoperability as first-class platform capabilities. Advancing the current baseline to production grade requires low-latency token streaming, durable token/cost accounting with enforceable spend caps, upstream prompt-cache optimization, permission-safe knowledge retrieval (RAG), deterministic verification of numeric and factual claims against tool outputs, and operator evaluation workflows.

Today `timewarp-architecture` ships an in-browser WebMCP + server relay baseline with several intentional initial limitations:

- **Buffered single-response relay:** `source/container-apps/web/projects/web-spa/features/application/agent/relay-chat-client.cs` (`RelayChatClient`) awaits a complete buffered turn response with no server-to-browser token streaming.
- **Browser-only threads & no eval capture:** `source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/` (`AgentAsk.razor`, `AskPrivacyBanner.razor`, `AskTurnFooter.razor`) holds conversation state strictly in browser memory with no optional server persistence, grading, or reproducible eval-case export.
- **Meters-only accounting & no prompt caching, RAG, or claim verification:** `source/container-apps/web/features/agent-chat/` (`ai-chat-client-factory-server.cs`, `ai-chat-client-cache-server.cs`, `agent-chat-admission-application.cs`, `site-chat-target-application.cs`, `user-chat-target-application.cs`) records OpenTelemetry GenAI meters only, with no PostgreSQL usage ledger, spend budgets, prompt-cache breakpoints, RAG pipeline, or tool-output claim verification.
- **Settled MCP vs REST/WebMCP boundary (task `602`):** Archived task `602` (`kanban/archived/602-generate-mcp-tools-from-operation-contracts/task.md`) and `source/container-apps/web/platform/agent-discovery/` (`mcp-endpoint-server.cs`, `mcp-tools-server.cs`) established that `POST /mcp` stays strictly for **anonymous discovery and onboarding**, while authenticated agent execution uses **REST/OpenAPI + DPoP** (`features/identity/agent-token-authentication-scheme-server.cs`) and **in-browser WebMCP** (`web-mcp-dispatcher.cs`, `WebMcpAgentSurface.razor`).

This RFC designs from first principles six cohesive upgrades while preserving task `602`'s architectural boundary:

1. **End-to-end server-to-browser token streaming** through YARP and `RelayChatClient` across multi-step WebMCP tool loops.
2. **Persisted PostgreSQL token/cost usage ledger & spend budget enforcement** (distinguishing site-funded targets from user BYOK).
3. **Provider-agnostic prompt-cache breakpoint support** over `Microsoft.Extensions.AI`.
4. **Permission-scoped knowledge & playbook retrieval (RAG).**
5. **Optional server-persisted thread review, grading & eval-case capture.**
6. **Deterministic numeric & claim verification hooks** checking assistant claims against tool outputs in the turn.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 732 --routine rfc`):

1. **Decision 1 — Streaming transport through YARP and client WebMCP tool loops:**
   - Compare HTTP streaming (SSE / NDJSON via `HttpCompletionOption.ResponseHeadersRead` in `RelayChatClient` and `IChatClient.GetStreamingResponseAsync`) against SignalR (`features/chat/chat-hub-server.cs`), verifying YARP response-buffering behavior, user abort cancellation propagation, and interleaving streamed text deltas with client-side WebMCP tool execution.
2. **Decision 2 — Usage ledger and budget-cap enforcement model:**
   - Compare atomic pre-call budget reservations/holds (reconciled on stream completion or abort) against post-turn ledger recording + admission circuit breakers in `agent-chat-admission-application.cs`, covering per-principal/per-tenant windows, model pricing metadata, BYOK (`user-chat-target-application.cs`) exemption from site spend caps, optional integration with `TimeWarp.402` `ICreditLedger`, and `SmokeNoPostgres` fallback.
3. **Decision 3 — Prompt-cache breakpoint abstraction over `Microsoft.Extensions.AI`:**
   - Design stable prefix ordering and cache-boundary annotations across system instructions (`agent-ask-instructions.cs`), WebMCP tool catalogs, and retrieved context so providers with explicit breakpoints (Anthropic) and automatic prefix caches (OpenAI, Gemini) both benefit and report cache hit/write tokens into the ledger.
4. **Decision 4 — Thread persistence privacy/opt-in model, grading, and eval-case capture:**
   - Determine how optional server thread storage aligns transparently with `AskPrivacyBanner.razor` (per-thread user share/feedback opt-in vs administrator-configured retention policy with explicit banner disclosure, `Microsoft.Extensions.Compliance.Redaction` scrubbing, user/admin grading, and exporting deterministic tool-mocked Jaribu eval fixtures).
5. **Decision 5 — RAG storage, chunking, and retrieval boundary (coordinating with Unified Live Search):**
   - Define how static playbooks/documentation and permission-gated domain content are chunked, indexed, and retrieved with citations, sharing PostgreSQL FTS / `pgvector` infrastructure with the Unified Live Search RFC without duplicating vector/index abstractions.
6. **Decision 6 — Deterministic numeric and claim verification architecture without blocking streaming:**
   - Design structured provenance metadata on tool results and a non-blocking end-of-segment / post-turn verifier that cross-checks rendered numbers, currencies, identifiers, and dates against actual tool outputs in the turn, deciding how ungrounded or mismatched figures surface in `AskTurnFooter.razor` / `AskAnswerBar.razor`.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 732 --routine rfc`):
  - Ground an evidence matrix in `source/container-apps/web/projects/web-spa/features/application/agent/`, `modals/agent-ask/`, `source/container-apps/web/features/agent-chat/`, `platform/agent-discovery/`, `features/settings/`, and archived task `602`.
  - Separate objective invariants (preserve task `602`: `POST /mcp` remains anonymous discovery only while authenticated agent calls use REST/OpenAPI + DPoP and in-browser WebMCP; never persist or export BYOK secret keys; keep `AskPrivacyBanner.razor` accurate to active storage policy) from Decisions 1–6.
  - Present first-principles options, trade-offs, and an author lean for each decision.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 732 --title "..."` with `Lands-with: 732` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Exposing authenticated product operations on `POST /mcp` (settled in task `602`).
- Hosting or fine-tuning local model weights inside the web container app.
- Unattended background mutations without an authenticated DPoP grant or interactive user confirmation.

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `RelayChatClient`, `modals/agent-ask/`, `features/agent-chat/`, YARP ingress behavior, and task `602`'s settled MCP boundary
- [ ] Separate objective privacy/protocol invariants from numbered Decisions 1–6 with first-principles options, trade-offs, and author leans in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 732 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Key client paths: `source/container-apps/web/projects/web-spa/features/application/agent/relay-chat-client.cs`, `web-mcp-dispatcher.cs`, and `source/container-apps/web/projects/web-spa/features/application/modals/agent-ask/`.
- Key server paths: `source/container-apps/web/features/agent-chat/` and `source/container-apps/web/platform/agent-discovery/`.
- Coordinate PostgreSQL FTS / `pgvector` indexing and hybrid retrieval directly with the Unified Live Search RFC.

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
