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

- Round 3 review, general, effort 1, budget 80, harness uncapped. Codex session 01a2d16b-d91c-7571-a5b4-0021b1dc7595 with read-only delta lookup by gpt-6-luna (/root/check).

- Round 2 review, general, effort 2, bound 120. Codex session 01a2d162-9f38-7290-b332-5eba2192238d with read-only child checklist and validation lookup by gpt-6-luna (/root/check).

- RFC oracle: Grok, ganda task-work routine rfc (2027-01-01)
- Implement-fix-2: Grok, review round 1 findings M1–M7 (2027-01-01)
- Implement-fix-3: Grok, review round 2 finding M3 (2027-01-01)

- Round 1 review, general, effort 2, turn cap 120. Codex session 01a2d153-c55f-77e2-9a10-27e5960149e6 with read-only source lookup by gpt-6-luna (/root/lookup).
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 120), artifacts verdict.json — 2027-01-01T12:59:25Z
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d155-7ef1-70f2-ba2f-1cdb59c7d02e, max-turns 500, Done — 2027-01-01T13:12:28Z
- Implement oracle: implement-fix-3 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2d164-307a-7f53-bc0f-2b57d521e475, max-turns 500, Done — 2027-01-01T13:22:03Z

## Spec corrections

The description asks for strong tenant isolation of data the new model owns. It does not name Principal, Credential, Role, `principal_roles`, Profile, Feedback, SiteSettings, or the credit ledger as rows that become tenant-owned in this RFC.

Change: those stay deployment-global. They are not tenant-safe, and this ballot does not claim they are isolated. Feedback stays a deployment inbox until a later task opts that slice in. The isolation rule for rows that do opt in is `skills/tw-tenancy`.

Review round 1 kept the task's goal and corrected the folded resolution. Each original line is the skill text the first fold-in shipped. The change is the skill, the matching resolution paragraph, and the child checklist.

- Original (isolation): "Listing the caller's memberships is a principal-scoped query, not the tenant filter." Change: discovery is `timewarp.memberships_for_caller()`, a `SECURITY DEFINER` function of the authenticated principal. A direct query with the organization setting unset still matches nothing, and tenant writes stay fail-closed. PostgreSQL tests for discovery and isolation are on `729-003`.
- Original (model): "`WorkspaceId` is an optional plain association." Change: that association also has a deferred composite foreign key `(OrganizationId, WorkspaceId)` → `Workspace (OrganizationId, Id)`. Writes and moves that commit a cross-organization pair are rejected in PostgreSQL and in memory. Cases are on `729-002` and `729-003`.
- Original (membership): "keyed by organization and principal." Change: one typed `MembershipId`, plus a unique index on `(OrganizationId, PrincipalId)`. The generator's one-«Id» rule stays. Generated mapping and duplicate-membership tests are on `729-002`.
- Original (membership index, after round 1): "A unique `Index` on `(OrganizationId, PrincipalId)` rejects a second membership for the same principal in the same organization. The generated mapping test asserts `HasKey` on `Id` and `HasIndex(...).IsUnique()` on that pair." Change: the unique pair is a second `IEntityTypeConfiguration<Membership>`, not a generated «Index». `OrganizationId` is the aggregation foreign key, the index reader accepts only a declared stored attribute or `Id`, and an attribute with that foreign key's name is rejected. `729-002` still rejects a duplicate membership, and it asserts the unique index on the built EF model. The generator is not widened.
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
- [x] Review round 2 M3 puts the membership unique pair in a second entity configuration, not a generated «Index»

## Results

The tenancy design stays opt-in. Review round 2 M3 is closed: the unique membership pair is a second `IEntityTypeConfiguration<Membership>`, not a generated «Index», because `OrganizationId` is the aggregation foreign key and the index reader accepts only a declared stored attribute or `Id`. Task `729-002` asserts that unique index on the built EF model and still rejects a duplicate membership. The generator is not widened. The rest of the fold-in is unchanged. Discovery is `timewarp.memberships_for_caller()`, a deferred composite foreign key keeps a workspace in the same organization, a verified host and a document slug that disagree are rejected before tenant data loads, and a grant is checked before the sharing organization is set. A name-only brand override replaces shipped secondary `#0085b2` with `#006f96`. The flag stays described as accepted design until `729-001` adds it. Principal, Credential, Role, `principal_roles`, Profile, Feedback, SiteSettings, and the credit ledger stay deployment-global.

### Review disposition

Round 3, general, effort 1. Clean after three rounds. All five bugs and two suggestions are fixed, with no nits, open findings, or exceptions. The RFC, skill, and task 729-002 agree on a separate EF configuration for membership uniqueness. PostgresDbContext scans the infrastructure assembly for configurations. Task 729-002 retains the model assertion and duplicate rejection. Reviewed the recorded build, skill lint, and audit without rerunning them. See `review/review-framework.md`, `review/round-3/merged.md`, and `review/round-3/verdict.json`.

Round 2, general, effort 2. Fix pass requested for M3. Four bugs and two suggestions were already fixed, one bug was open, and there were no nits or exceptions. This pass puts the unique pair in a second entity configuration and keeps the duplicate-membership rejection on `729-002`. See `review/review-framework.md`, `review/round-2/merged.md` and `review/round-2/verdict.json`.

Round 1, general, effort 2, requested a fix on M1–M7. This pass folds those seven findings into the skill, the resolution, and the five child tasks. The host records the review in `review/review-framework.md`, `review/round-1/merged.md`, and `review/round-1/verdict.json`.

### How to validate

Smoke: read the Membership section of `skills/tw-tenancy/SKILL.md`, Decision 4 in `rfc/rfc.md`, and the membership items in `729-002`. Confirm the unique pair is a second `IEntityTypeConfiguration<Membership>`, the model does not declare an «Index» on `OrganizationId`, and the duplicate-membership rejection stays on `729-002` together with an assertion of the unique index on the built EF model.

Expect: the generated configuration stays `HasKey` on `MembershipId` and does not emit that index. The index reader is not extended. A second membership for the same principal in the same organization is rejected in memory and by the unique index.

This pass edits the skill, the RFC resolution, and `729-002`. It edits no production C# and no test file, so there is no targeted test run. No page, stylesheet, or script changed, so there is no screenshot.

- `./bin/dev build` — PASS, 0 Error(s), 0 Warning(s) in 78.4s (log `artifacts/dev-logs/build.log`).
- `./bin/dev lint-skills` — 18 skill specs passed, including `tw-tenancy`.
- `ganda repo audit --fix` — pass, 49 passed, 0 failed, 5 warnings. The warnings are existing (`build-settings`, `gitignore-scope`, `workflow-settings`, `written-paths`) plus `kanban-landed` info for live walks 727, 728, 731, and 736. `--fix` changed no file.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6, M7
- Implement-fix-2: folded M1–M7 into the skill and the child tasks
- Round 2: Blocked — open M3
- Implement-fix-3: the membership unique pair is a second entity configuration
- Round 3 — clean. M3 verified and M1–M7 fixed.
- Round 3: Done
