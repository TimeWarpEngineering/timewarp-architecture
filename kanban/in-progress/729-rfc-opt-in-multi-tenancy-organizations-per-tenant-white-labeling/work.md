# Work

## Goal (implementer restatement)

Author an opt-in multi-tenancy RFC on this task and fold the accepted decisions in here. Single-tenant generated apps stay free of tenant columns, switchers, and query filters. The deployment today is one shared data space: one `BrandOptions` section, roles evaluated per `PrincipalId`, and Entra accepted tenants that only decide who may sign in.

- Opt-in `Organization` / `Workspace` / `Location` domain model built on RFC 724's Ramani ownership rules.
- Ambient `ITenantContext` and deterministic tenant resolution across SSR, Blazor WebAssembly, REST/OpenAPI, DPoP agent tokens, and background jobs.
- Tenant-scoped roles and memberships, with an explicit boundary between tenant roles and deployment-level platform operators.
- EF Core global query filters and/or PostgreSQL Row-Level Security isolation.
- Per-tenant runtime co-branding overrides layered over `BrandOptions` and `--twe-*` role tokens.
- Revocable cross-tenant sharing consent, and a `.template.config/template.json` opt-in so single-tenant apps do not carry unused tenant columns or a switcher.
- Decision 1: data isolation enforcement (EF Core filters vs PostgreSQL RLS vs defense-in-depth), aligned with RFC 724, including how tenant-owned aggregates express `◇` ownership so generated mappings use `Restrict`, leave no orphan rows, and require explicit reassignment.
- Decision 2: organizational hierarchy depth (flat `Organization` vs `Organization` → `Workspace` / `Location`), respecting the current ownership rules for same-type trees.
- Decision 3: tenant resolution across browser, SPA stores, DPoP agents, and background jobs (route prefix, hostname, session selection, header or token claim), including SSR first paint and cross-tab store bleed.
- Decision 4: tenant-scoped RBAC versus the global platform-administrator boundary, so `PermissionIds.AdminAccess` does not implicitly read or mutate tenant data without an explicit audited context or a read-only View As session.
- Decision 5: per-tenant runtime branding overrides on `BrandOptions` (name, logo and icon assets, color seeds into `--twe-*`), WCAG contrast in light and dark, and flash-free SSR first paint.
- Decision 6: revocable audited cross-tenant grants, and the `template.json` symbol / `#if` boundary.
- Ground the evidence matrix in settled RFC 724, `BrandOptions` (`tw-brand`), `features/admin/roles/`, `features/admin/principals/`, `features/identity/entra-organization-application.cs`, and `.template.config/template.json`.
- Separate objective invariants (fail-closed isolation when tenant context is absent; 724's non-orphan ownership matrix; WCAG contrast on brand overrides; component CSS reads `--twe-*` role tokens only) from Decisions 1–6.
- Present first-principles options, trade-offs, and an author lean for each decision.
- Collect independent multi-reviewer ballots, including an adversarial reviewer, under `## Reviewer opinions`. Re-verify falsifiable claims against the codebase. Complete the tally table.
- Fold accepted decisions into authoritative artifacts on this task (Design regions, skill guidance) and reserve child implementation tasks with `ganda kanban reserve --parent 729` and `Lands-with: 729`. Do not open an "Apply RFC resolutions" task.
- Record ballot outcomes, the child-task breakdown and deferrals, and validation steps in `work.md` (`## Results`).

## Session

- RFC oracle: Grok, ganda task-work routine rfc (2027-01-01)

- Round 1 review, general, effort 2, turn cap 120. Codex session 01a2d153-c55f-77e2-9a10-27e5960149e6 with read-only source lookup by gpt-6-luna (/root/lookup).
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts verdict.json — 2027-01-01T12:59:25Z

## Spec corrections

The description asks for strong tenant isolation of data the new model owns. It does not name Principal, Credential, Role, `principal_roles`, Profile, Feedback, SiteSettings, or the credit ledger as rows that become tenant-owned in this RFC.

Change: those stay deployment-global. They are not tenant-safe, and this ballot does not claim they are isolated. Feedback stays a deployment inbox until a later task opts that slice in. The isolation rule for rows that do opt in is `skills/tw-tenancy`.

## Checklist additions

- [ ] `729-001` adds the `tenancy` flag and fail-closed request resolution
- [ ] `729-002` adds organization, workspace, and membership
- [ ] `729-003` adds filters, the write stamp, the app role, and row-level security
- [ ] `729-004` composes the tenant brand on first paint
- [ ] `729-005` adds revocable cross-tenant grants

## Results

Three reviewers balloted the six decisions. Persistence and product accepted defense in depth and the workspace association. The adversarial review showed today's Postgres login owns the tables and that `SET LOCAL` outside a transaction does nothing, so row-level security waits on a separate app role. Product showed the HTML brand URLs do not see `/o/{slug}` with the current base href, and that a membership must not store `RoleIds.AdministratorRoleId` because that role includes `admin.access`. The maintainer resolution is `skills/tw-tenancy/SKILL.md`: filters and a write stamp on every host, path or verified host for the document and an explicit organization id for `/api` and gRPC, membership kind with no `RoleId`, brand composition plus the light-mode text and focus pairs, and a `tenancy` flag that defaults to false. Design notes on `BrandOptions`, `RolesModel`, and `PrincipalRoleAssignmentsModel` point at the skill. `729-001` through `729-005` implement it and each carries `Lands-with: 729`. Principal, Credential, Role, `principal_roles`, Profile, Feedback, SiteSettings, and the credit ledger stay deployment-global. `ganda repo audit --fix` bumped `<Version>` in `source/Directory.Build.props` from `2.0.0-beta.55` to `2.0.0-beta.56`.

### Review disposition

Round 1, general, effort 2. Fix pass requested on this task. Five bugs and two suggestions remain open (M1–M7). The restatement matches the original task. The RFC and child tasks need consistent rules for membership discovery, workspace ownership checks, membership keys, document resolution, and grant authorization. The default brand contrast and availability of the proposed flag also need clarification. The host records the review in `review/review-framework.md`, `review/round-1/merged.md`, and `review/round-1/verdict.json`.

### How to validate

- `./bin/dev build` — PASS, 0 Error(s), 0 Warning(s) (log `/tmp/729-build.log`).
- `./bin/dev test --no-build tests/container-apps/web/web-spa-integration-tests/configuration/brand-options-tests.cs` — passed in 16.6s. This file is a csproj test, not a `#if !JARIBU_MULTI` runfile. CI runs it.
- `./bin/dev test --no-build tests/container-apps/web/web-domain-tests/domain-model/roles-model-definition-tests.cs` — passed in 10.0s. Csproj test, not a standalone runfile. CI runs it.
- `./bin/dev test --no-build tests/container-apps/web/web-domain-tests/domain-model/principal-grant-model-definition-tests.cs` — passed in 6.6s. Csproj test, not a standalone runfile. CI runs it.
- The three files ran in one `./bin/dev test --no-build` call: PASS, 3 passed, 0 failed.
- `./bin/dev lint-skills` — 18 skill specs passed, including `tw-tenancy`.
- `ganda repo audit --fix` — pass, 49 passed, 0 failed, 5 warnings. The warnings are existing (`written-paths` on old kitchens, `build-settings`, `gitignore-scope`, `workflow-settings`) plus `kanban-landed` info for live walks 728 and 736. `--fix` wrote the version bump above.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7
