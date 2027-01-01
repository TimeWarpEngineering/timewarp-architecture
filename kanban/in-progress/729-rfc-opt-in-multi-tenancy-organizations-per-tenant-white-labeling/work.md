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

- Round 2 review, general, effort 2, bound 120. Codex session 01a2d162-9f38-7290-b332-5eba2192238d with read-only child checklist and validation lookup by gpt-6-luna (/root/check).

- RFC oracle: Grok, ganda task-work routine rfc (2027-01-01)
- Implement-fix-2: Grok, review round 1 findings M1–M7 (2027-01-01)

- Round 1 review, general, effort 2, turn cap 120. Codex session 01a2d153-c55f-77e2-9a10-27e5960149e6 with read-only source lookup by gpt-6-luna (/root/lookup).
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts verdict.json — 2027-01-01T12:59:25Z
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d155-7ef1-70f2-ba2f-1cdb59c7d02e, max-turns 500, Done — 2027-01-01T13:12:28Z

## Spec corrections

The description asks for strong tenant isolation of data the new model owns. It does not name Principal, Credential, Role, `principal_roles`, Profile, Feedback, SiteSettings, or the credit ledger as rows that become tenant-owned in this RFC.

Change: those stay deployment-global. They are not tenant-safe, and this ballot does not claim they are isolated. Feedback stays a deployment inbox until a later task opts that slice in. The isolation rule for rows that do opt in is `skills/tw-tenancy`.

Review round 1 kept the task's goal and corrected the folded resolution. Each original line is the skill text the first fold-in shipped. The change is the skill, the matching resolution paragraph, and the child checklist.

- Original (isolation): "Listing the caller's memberships is a principal-scoped query, not the tenant filter." Change: discovery is `timewarp.memberships_for_caller()`, a `SECURITY DEFINER` function of the authenticated principal. A direct query with the organization setting unset still matches nothing, and tenant writes stay fail-closed. PostgreSQL tests for discovery and isolation are on `729-003`.
- Original (model): "`WorkspaceId` is an optional plain association." Change: that association also has a deferred composite foreign key `(OrganizationId, WorkspaceId)` → `Workspace (OrganizationId, Id)`. Writes and moves that commit a cross-organization pair are rejected in PostgreSQL and in memory. Cases are on `729-002` and `729-003`.
- Original (membership): "keyed by organization and principal." Change: one typed `MembershipId`, plus a unique index on `(OrganizationId, PrincipalId)`. The generator's one-«Id» rule stays. Generated mapping and duplicate-membership tests are on `729-002`.
- Original (resolution): "The HTML document's tenant is `/o/{slug}/...` or a verified hostname that maps to one organization." Change: when both resolve, they must name the same organization. A disagreement, or an unknown slug, is rejected before HTML or tenant data. Matching, conflicting, and unknown-slug cases are on `729-001`.
- Original (grants): "`Revoke` is checked on every request." Change: every use also checks current expiry, grantee organization, optional principal restriction, and scope. `grants_for_caller()` is how the grantee reads a grant that row security filters to the sharing organization. The sharing context is set only after the checks, and the use record is inserted in that transaction. Denial cases and an audited success are on `729-005`.
- Original (brand): the contrast list, with empty fields inheriting the deployment section. Change: the shipped `Secondary` `#0085b2` is 4.2018:1 on white. A tenancy composition replaces an empty failing role color with the tenancy default. `Secondary` becomes `#006f96`. The ratios stay. A name-only override against the shipped section is on `729-004`. A generation without the flag still serves `#0085b2`.
- Original (flag): the skill stated `--tenancy true` and a smoke variant as the current rule. Change: the status says the design is accepted and the template has no `tenancy` symbol until `729-001`, which then updates that status and checks the generated skill against `template.json`.

## Checklist additions

- [ ] `729-001` adds the `tenancy` flag and fail-closed request resolution
- [ ] `729-002` adds organization, workspace, and membership
- [ ] `729-003` adds filters, the write stamp, the app role, and row-level security
- [ ] `729-004` composes the tenant brand on first paint
- [ ] `729-005` adds revocable cross-tenant grants
- [x] Review M1–M7 are folded into `skills/tw-tenancy` and into `729-001` through `729-005`

## Results

The tenancy design stays opt-in, with filters and a write stamp on every host and row-level security only behind a separate app role. Review round 1 is folded into `skills/tw-tenancy` and children `729-001` through `729-005`. Membership discovery is `timewarp.memberships_for_caller()` because the `FOR ALL` policy matches nothing before an organization is selected, and tenant writes stay fail-closed. A deferred composite foreign key keeps a workspace in the same organization as the business row. Membership has a typed `MembershipId` and a unique organization/principal index, so the aggregate generator stays one id. A verified host and a document slug that disagree are rejected before tenant data loads. A cross-tenant grant is checked for expiry, grantee, principal, scope, and revocation before the sharing organization is set, and a successful use writes an audit record. A name-only brand override replaces the shipped secondary `#0085b2` (4.2018:1 on white) with `#006f96` without lowering the contrast pairs. The skill describes the flag as accepted design until `729-001` adds it. Principal, Credential, Role, `principal_roles`, Profile, Feedback, SiteSettings, and the credit ledger stay deployment-global.

### Review disposition

Round 2, general, effort 2. Fix pass requested for M3. Four bugs and two suggestions are fixed, one bug remains open, and there are no nits or exceptions. The restatement matches the task. The typed membership key works, but the index reader rejects the generated organization foreign key. Task 729-002 needs to specify separate EF configuration for the unique pair or include generator support for indexing relationship keys. See `review/review-framework.md`, `review/round-2/merged.md` and `review/round-2/verdict.json`.

Round 1, general, effort 2, requested a fix on M1–M7. This pass folds those seven findings into the skill, the resolution, and the five child tasks. The host records the review in `review/review-framework.md`, `review/round-1/merged.md`, and `review/round-1/verdict.json`.

### How to validate

Smoke: read `skills/tw-tenancy/SKILL.md` and the checklists in `729-001` through `729-005`. Confirm each finding has a rule and a child item: discovery function (M1, `729-003`), same-organization workspace key (M2, `729-002` and `729-003`), `MembershipId` plus unique pair (M3, `729-002`), matching, conflicting, and unknown-slug documents (M4, `729-001`), grant denial and audited success (M5, `729-005`), name-only override to `#006f96` (M6, `729-004`), and a pending flag status that `729-001` replaces (M7).

Expect: the status names today's symbols `grpc`, `api`, `web`, `yarp`, and `postgres` and no `tenancy` symbol. `memberships_for_caller()` returns only the authenticated principal and does not set `timewarp.organization_id`. A commit that pairs a row with another organization's workspace is rejected. Host A with slug B is rejected before HTML. An expired, wrong-grantee, wrong-principal, out-of-scope, or revoked grant does not set the sharing organization. A name-only save against shipped `appsettings.json` composes secondary `#006f96` at 4.5:1 or better on white, and a generation without the flag still serves `#0085b2`.

This pass edits the skill, the RFC resolution, `AGENTS.md`, and the child task files. It edits no production C# and no test file, so there is no targeted test run. No page, stylesheet, or script changed, so there is no screenshot.

- `./bin/dev build` — PASS, 0 Error(s), 0 Warning(s) in 151.4s (log `/tmp/729-fix-build.log`).
- `./bin/dev lint-skills` — 18 skill specs passed, including `tw-tenancy` (log `/tmp/729-fix-lint-skills.log`).
- `ganda repo audit --fix` — pass, 49 passed, 0 failed, 5 warnings. The warnings are existing (`build-settings`, `gitignore-scope`, `workflow-settings`, `written-paths`) plus `kanban-landed` info for live walks 728 and 731. `--fix` changed no file.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7
- Implement-fix-2: folded M1–M7 into the skill and the child tasks
- Round 2: Blocked — open M3
