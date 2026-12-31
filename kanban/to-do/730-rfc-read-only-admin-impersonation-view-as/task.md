# RFC: Read-Only Admin Impersonation ("View As")

## Description

Operators and administrators supporting production `timewarp-architecture` applications need a principled way to diagnose user- and tenant-reported issues by viewing the live application under a target principal's (or tenant's) effective roles, permissions, navigation visibility, and query filters — while guaranteeing that no mutation can execute under the viewed identity and that audit attribution remains unambiguous.

Today `timewarp-architecture` has no user or tenant impersonation mechanism:

- `source/container-apps/web/features/agent-links/` (`agent-human-link-domain.cs`, `agent-link-delegation-source-application.cs`) and `source/container-apps/web/features/identity/agent-token-authentication-scheme-server.cs` — implement **human-to-agent delegation** (an autonomous DPoP agent acting within explicit human-granted scopes), which is delegation rather than administrator UI "View As".
- `source/container-apps/web/features/identity/get-current-session/` and `source/container-apps/web/features/admin/principals/` (`principal-role-claims-transformation-server.cs`, `effective-roles-resolver-application.cs`, `account-lock-service-application.cs`) — evaluate a single authenticated principal with no actor/subject overlay context.
- `source/container-apps/web/projects/web-spa/features/application/` — initializes `TimeWarp.State` stores and the in-browser WebMCP tool surface (`agent-surface-state.cs`) directly for the primary session.

This RFC designs from first principles a strictly read-only administrator **"View As"** architecture:

1. **Time-boxed, signed read-only "View As" session** carrying both the authenticated operator (`ActorPrincipalId`) and the viewed target (`SubjectPrincipalId` and optional tenant scope).
2. **Centralized write-blocking enforcement** rejecting state-mutating operations with deterministic diagnostics across every entry point.
3. **Persistent, non-dismissible UI banner with instant one-click exit** and complete client-store isolation on enter and exit.
4. **Immutable audit trail** recording session initiation, reason/context, blocked write attempts, expiry, and exit.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 730 --routine rfc`):

1. **Decision 1 — Session / token / cookie mechanism, instant revocation, and maximum TTL:**
   - Compare a Data-Protection-signed HTTP-only View-As overlay cookie alongside (never overwriting) the operator's primary session cookie vs a server-persisted View-As lease row referenced by cookie ID across instant server-side revocation (if the operator's own account is locked or loses permission), hard short max TTL with no silent sliding extension, and multi-tab behavior.
2. **Decision 2 — Centralized write-blocking enforcement layer (defense in depth):**
   - Evaluate layering HTTP/FastEndpoints pre-processor/middleware write blocking + `TimeWarp.Mediator` pipeline rejection of `ICommand<…>` and `IIdempotentCommand<…>` + EF Core `SaveChanges` read-only request-scope guard, and define the structured `SharedProblemDetails` response surfaced in `web-spa`.
3. **Decision 3 — Ambient side-effect suppression and read-only POST exceptions:**
   - Audit every implicit write triggered during normal read flows in `timewarp-architecture` — including `CredentialUsageRecorder` last-used stamps, seed-on-read initializers, browser `SessionStorage` form drafts (task `541`), and WebMCP mutating tool advertisement (`AgentSurfaceState`) — to ensure zero side effects touch the viewed principal, and decide whether any non-mutating POST queries (e.g., complex read queries or sandboxed diagnostic previews) are allowed or uniformly refused.
4. **Decision 4 — Persistent UI chrome banner, `TimeWarp.State` store isolation, and guaranteed exit:**
   - Define how `GetCurrentSession` models View-As state, how app chrome renders an unmistakable banner with remaining TTL and one-click exit (reachable even when the viewed user lacks permissions for the current route or hits an error boundary), and how `TimeWarp.State` stores reset cleanly on enter and exit so cached state never leaks across principals.
5. **Decision 5 — Authorization rules, target restrictions, audit log schema, and multi-tenancy interaction:**
   - Specify required permissions to initiate View-As, target eligibility guards (such as disallowing impersonation of peer/higher administrators, viewing locked accounts safely for diagnosis, mandatory reason capture, and optional tenant-admin consent when multi-tenancy is active), and the durable audit schema + `/Admin` review surface.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 730 --routine rfc`):
  - Ground an evidence matrix in `source/container-apps/web/features/identity/`, `features/admin/principals/`, `features/agent-links/`, `platform/authorization/`, and `projects/web-spa/`.
  - Separate objective security invariants (never overwrite the operator's underlying credential/session; never permit privilege escalation; immediately invalidate View-As if the operator session ends or is locked; never stamp last-used activity on the viewed user) from Decisions 1–5.
  - Present first-principles options, trade-offs, and an author lean for each decision.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 730 --title "..."` with `Lands-with: 730` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Read-write impersonation (executing mutations as another human user is excluded by design).
- Changes to DPoP human-to-agent delegation (`features/agent-links/`).
- Live WebRTC co-browsing or remote desktop control.

## Checklist

- [ ] Verify evidence matrix in `rfc/rfc.md` against `features/identity/`, `features/admin/principals/`, `features/agent-links/`, `platform/authorization/`, and `web-spa` state/navigation lifecycle
- [ ] Separate objective security invariants from numbered Decisions 1–5 with first-principles options, trade-offs, and author leans in `rfc/rfc.md`
- [ ] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [ ] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [ ] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 730 --title "..."`) where implementation spans multiple slices
- [ ] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Existing authentication & role resolution paths: `source/container-apps/web/features/identity/get-current-session/`, `source/container-apps/web/features/admin/principals/principal-role-claims-transformation-server.cs`, and `source/container-apps/web/features/admin/principals/account-lock-service-application.cs`.
- Keep terminology and claim types strictly distinct from `source/container-apps/web/features/agent-links/` (human-to-agent delegation).

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
