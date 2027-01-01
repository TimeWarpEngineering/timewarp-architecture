# RFC: Opt-In Multi-Tenancy, Organizations & Per-Tenant White-Labeling

## Description

Multi-organization SaaS applications built on `timewarp-architecture` — hosting multiple customer organizations and sub-units or locations within a single deployment — need strong tenant data isolation, tenant-scoped memberships and RBAC, optional per-tenant runtime co-branding, and revocable cross-tenant access grants. At the same time, single-tenant applications generated from the template must pay zero multi-tenant complexity when multi-tenancy is not enabled.

Today `timewarp-architecture` is single-tenant across data persistence, authorization, and branding:

- **Branding:** `BrandOptions` (`source/container-apps/web/projects/web-spa/configuration/brand-options.cs`, `brand-stylesheet.cs`, `brand-document.cs`, `brand-options-validator.cs`, and `source/container-apps/web/projects/web-server/brand-endpoints.cs`) configures one deployment-wide brand from static configuration (`tw-brand`).
- **RBAC & principals:** `source/container-apps/web/features/admin/roles/` (`roles-model.cs`, `role-domain.cs`) and `source/container-apps/web/features/admin/principals/` (`principal-role-assignments-model.cs`, `effective-roles-resolver-application.cs`, `principal-role-claims-transformation-server.cs`) evaluate roles globally per `PrincipalId`.
- **Entra multi-org sign-in:** `source/container-apps/web/features/identity/entra-organization-application.cs` and `entra-issuer-validator-server.cs` allow principals from multiple accepted Microsoft 365 tenants to sign in (task `721`), but all signed-in principals share one global application data space.
- **Domain ownership foundation:** Settled RFC `724` (`kanban/done/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/task.md` and `rfc/rfc.md`) defined model-driven Ramani ownership (`◆` composition vs `◇` organizational aggregation with `Restrict` delete by default, using `Tenant` owning `Orders` under the logical application singleton as the canonical example).

This RFC designs from first principles an opt-in multi-tenancy, organizational hierarchy, and per-tenant white-labeling architecture aligned directly with RFC `724`:

1. **Opt-in `Organization` / `Workspace` / `Location` domain model** built on `724`'s Ramani ownership rules.
2. **Ambient `ITenantContext`** and deterministic tenant resolution across SSR, Blazor WebAssembly, REST/OpenAPI, DPoP agent tokens, and background jobs.
3. **Tenant-scoped roles & memberships** with explicit boundaries separating tenant roles from deployment-level platform operators.
4. **EF Core global query filters and/or PostgreSQL Row-Level Security (RLS)** isolation enforcement.
5. **Per-tenant runtime co-branding overrides** layered cleanly over `BrandOptions` and `--twe-*` role tokens.
6. **Revocable cross-tenant sharing consent** for external advisors, auditors, or partner organizations.

## Propagation

likely

## Open decisions for RFC ballot

Resolve the following numbered architectural decisions in `rfc/rfc.md` using `tw-rfc-ballot` (`ganda task work 729 --routine rfc`):

1. **Decision 1 — Data isolation enforcement (EF Core filters vs PostgreSQL RLS vs defense-in-depth) aligned with RFC `724`:**
   - Compare single-schema `TenantId` + EF Core global query filters + write-stamping save interceptors against PostgreSQL Row-Level Security (`SET LOCAL` transaction variables compatible with connection poolers), or combining both as defense in depth.
   - Define how tenant-owned aggregates express ownership in Ramani class models so generated EF mappings honor RFC `724`'s `◇` organizational aggregation (`Restrict` delete, zero orphan rows, explicit reassignment).
2. **Decision 2 — Organizational hierarchy depth (`Organization` vs `Organization -> Workspace / Location`):**
   - Evaluate a flat `Organization` (`Tenant`) model vs a bounded two-tier `Organization -> Workspace / Location` (or multi-unit) scope model (respecting `724`'s `TWE022` rules on recursive same-type trees) so both flat SaaS tenants and multi-unit organizations are supported cleanly.
3. **Decision 3 — Tenant resolution strategy across browser, SPA stores, DPoP agents, and background jobs:**
   - Compare URL route prefix, hostname/subdomain, session-selected active tenant, and explicit header/token-claim resolution across SSR first paint, Blazor WebAssembly `TimeWarp.State` stores (preventing cross-tab tenant state bleed), tenant-scoped DPoP agent grants, and queued background work.
4. **Decision 4 — Tenant-scoped RBAC and global platform-administrator boundary crossing:**
   - Define how role definitions and `PrincipalRoleAssignment` separate platform-operator permissions (`PermissionIds.AdminAccess`) from tenant-scoped memberships so global administrators never implicitly read or mutate tenant data through ordinary user endpoints without an explicit, audited cross-tenant context or read-only "View As" session.
5. **Decision 5 — Per-tenant runtime branding overrides on top of `BrandOptions`:**
   - Specify how a tenant overrides allowed `BrandOptions` inputs (display name, logo/icon assets, brand color seeds feeding `brand-stylesheet.cs` into `--twe-*` role tokens) while enforcing `brand-options-validator.cs` WCAG contrast rules in light/dark modes and preserving flash-free SSR first paint (`tw-brand`, `tw-blazor-css-strategy`).
6. **Decision 6 — Revocable cross-tenant consent & `.template.config/template.json` opt-in packaging:**
   - Model revocable, audited cross-tenant grants between organizations and decide the `.template.config/template.json` opt-in symbol / `#if` boundaries so single-tenant generated apps stay free of unused tenant columns and switchers.

## Requirements

- Author `rfc/rfc.md` under this task folder following `tw-rfc-ballot` (`ganda task work 729 --routine rfc`):
  - Ground an evidence matrix in settled RFC `724` (`kanban/done/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/`), `source/container-apps/web/projects/web-spa/configuration/brand-*`, `source/container-apps/web/features/admin/roles/`, `features/admin/principals/`, `features/identity/entra-organization-application.cs`, and `.template.config/template.json`.
  - Separate objective invariants (fail-closed isolation when tenant context is absent; strict adherence to `724`'s non-orphan ownership matrix; WCAG contrast validation on brand overrides; component CSS reading `--twe-*` role tokens only) from Decisions 1–6.
  - Present first-principles options, trade-offs, and an author lean for each decision.
  - Collect independent multi-reviewer ballots (including an adversarial reviewer) under `## Reviewer opinions`, re-verify falsifiable claims against the codebase, and complete the tally table.
- Fold accepted decisions into authoritative artifacts on this host task (Design regions, skill/ADR guidance, or foundational contracts as appropriate, plus child implementation tasks created via `ganda kanban reserve --parent 729 --title "..."` with `Lands-with: 729` for multi-slice implementation — never a separate "Apply RFC resolutions" task).
- Record ballot outcomes, child task breakdown / deferrals, and validation steps in `work.md` (`## Results`).

## Out of scope

- Database-per-tenant or schema-per-tenant physical provisioning orchestration (compare trade-offs briefly if helpful, keeping single-schema logical isolation as the scope).
- Arbitrary per-tenant custom CSS injection (overrides flow strictly through validated `BrandOptions` and `--twe-*` role tokens).
- Automated external DNS / ACME certificate provisioning beyond hostname routing hooks.

## Checklist

- [x] Verify evidence matrix in `rfc/rfc.md` against settled RFC `724`, `BrandOptions` (`tw-brand`), `features/admin/roles/`, `features/admin/principals/`, and `features/identity/entra-organization-application.cs`
- [x] Separate objective fail-closed isolation and ownership invariants from numbered Decisions 1–6 with first-principles options, trade-offs, and author leans in `rfc/rfc.md`
- [x] Collect independent multi-reviewer ballots (including adversarial review) in `rfc/rfc.md` and re-verify falsifiable claims against the repo
- [x] Complete tally table and resolve any dissent in `rfc/rfc.md`
- [x] Fold accepted decisions into authoritative artifacts on this task and reserve child implementation tasks (`ganda kanban reserve --parent 729 --title "..."`) where implementation spans multiple slices
- [x] Record summary, child task breakdown / deferrals, and validation commands in `work.md` (`## Results`)

## Notes

- Build directly on settled RFC `724` (`kanban/done/724-rfc-model-driven-ownership-orphan-prevention-and-delete-behavior/rfc/rfc.md`, already merged on `master`) so `Tenant` / `Organization` ownership, FK `OnDelete(Restrict)` defaults, and Ramani stereotypes align seamlessly.
- Coordinate cross-tenant support diagnostics with Read-Only Admin Impersonation ("View As") and tenant brand asset storage with Shared Blob Storage (`IBlobStore`).

## Session

- Created: adb1dba7-bdb0-4920-b8b2-4a261e622d90 (2026-12-31)
