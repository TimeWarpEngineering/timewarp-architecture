## Session

2027-01-02 · Codex implementer · uncapped
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-02T09:10:45Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 63d97204-203a-4fa5-804d-c8713b513cf9, max-turns 120, artifacts verdict.json — 2027-01-02T09:15:17Z

## Goal (implementer restatement)

Add the opt-in `tenancy` template symbol and a fail-closed tenant context, and resolve the tenant for the HTML document, for `/api` and gRPC, for a DPoP grant, and for a background payload. The binding rules are `skills/tw-tenancy/SKILL.md` (task 729). This task does not add organization rows, query filters, brand overrides, or grants.
- `tenancy` is a `.template.config/template.json` bool with `defaultValue` false. `DefineConstants` lists it only on the monorepo projects that compile a `#if (tenancy)` or `#if (tenancy && postgres)` region. `(!tenancy)` is ready for the feature folders the later children add
- `TemplateSmokeMatrix` has an explicit tenancy-on variant. `SmokeDefault` still passes no extra arguments
- When that symbol and that variant exist, replace the pending status in `skills/tw-tenancy/SKILL.md` with the availability `.template.config/template.json` and `TemplateSmokeMatrix` actually have. Check the generated app's copy of the skill against those template options
- Absent or blank tenant context fails closed on a tenant endpoint. A single-tenant generation has no organization column, no switcher, and no tenant filter
- The HTML document's tenant is `/o/{slug}/...` or a verified hostname mapped to one organization. An unverified `Host` is ignored. When both are present they must name the same organization. A disagreement, or a slug that names no organization, is rejected before HTML is rendered and before tenant data is loaded. Brand document URLs and that document's base href include the same tenant
- A verified hostname for organization A and `/o/{slug}` for A resolve the document tenant to A
- A verified hostname for organization A and `/o/{slug}` for B are rejected before HTML is rendered and before tenant data is loaded
- `/o/{slug}` that names no organization is rejected before HTML is rendered and before tenant data is loaded, including when the `Host` is a verified hostname for another organization
- `/api/...` and gRPC take the organization id the caller sends. Authorize it through a membership port that returns no row until task 729-002 registers a store. Do not compare the id to the URL path and do not read `Referer`
- A cookie and `localStorage` are not the authority. `FormDraftState` keys include the organization id before a draft is stored for a tenant page. `BrandThemeScript` may keep the shared light/dark mode and does not write a tenant seed into `fluentui-blazor:theme-settings`
- When `AgentTokenGrant` carries an organization id, the handler sets the context from the grant. A grant without one fails tenant endpoints. A request header cannot widen the grant. The database column is task 729-005
- A background payload carries the organization id. Do not add a queue (task 728). One origin has one installed manifest. A verified host is the install that belongs to one organization
View As stays task 730. Membership rows and the platform-role boundary are task 729-002. The PostgreSQL membership discovery function is task 729-003.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6

## Notes

- Mark a tenant endpoint with `TenantEndpointAttribute`. The membership port checks the authenticated principal and a single `X-Organization-Id` header. The default implementation denies membership and resolves no hosts or slugs. gRPC needs an authenticated principal before membership can succeed.
- Both authentication handlers bind the validated grant after proof checks. An unbound grant cannot fall back to membership. A conflicting header returns 403.
- The directory verifies the public host selected by the existing ingress accessor. Document identity flows to the draft session independently of authorization. A root manifest start URL keeps one installation per origin.
- The first matrix run caught a tenancy-only import in the default generation. Moving imports under the excluded folder fixed it. A temporary local Aspire launch profile avoided occupied ports and was removed after capture.

## Results

Added opt-in tenant resolution for documents, marked API and gRPC endpoints, validated agent grants and background payloads. Unknown slugs and conflicting verified hosts fail before rendering. Tenant drafts use organization-specific keys, and the theme script keeps tenant colors out of shared storage. The template defaults to single tenancy. Organization and membership stores, database changes and tenant branding remain separate tasks.

### How to validate

- Smoke with `./bin/dev build`. Passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/tenancy-tests.cs` passed 3/3 through the project filter. This file is a project test, without a standalone JARIBU_MULTI guard. Expect matching selectors to render scoped URLs, mismatches to return 404, and absent membership or unbound grants to deny access.
- `./bin/dev check-version` passed. Source is 2.0.0-beta.56.
- `./bin/dev lint-skills` passed.
- `./bin/dev template-smoke --matrix` passed all nine variants. Expect SmokeDefault to omit the tenant middleware and SmokeTenancy to register it on all three servers. Both generated skill copies describe the false default and explicit opt-in.
- `./bin/dev run --launch-profile tenancy729` with temporary local ports and Playwright CLI showed the [anonymous platform shell](evidence/app.png) at `/`. Expect the home page to render and `/o/unknown/` to return 404, as observed.
- `ganda repo audit --fix` passed 49 checks with 0 failures. Five warnings covered build settings, gitignore scope, TimeWarp.Mail version lookup, workflow settings and unmatched paths.

### Review

- Round 1 (effort 2, roster general, head c78920d61): 2 bugs, 3 suggestions and 1 nit, all open. Disposition pending a fix pass. Findings are in `review/round-1/`.
