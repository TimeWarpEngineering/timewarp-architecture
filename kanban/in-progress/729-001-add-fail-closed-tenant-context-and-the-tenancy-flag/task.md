# Add fail-closed tenant context and the tenancy flag

Lands-with: 729

## Description

Add the opt-in `tenancy` template symbol and a fail-closed tenant context, and resolve the tenant for the HTML document, for `/api` and gRPC, for a DPoP grant, and for a background payload. The binding rules are `skills/tw-tenancy/SKILL.md` (task 729). This task does not add organization rows, query filters, brand overrides, or grants.

## Checklist

- [x] `tenancy` is a `.template.config/template.json` bool with `defaultValue` false. `DefineConstants` lists it only on the monorepo projects that compile a `#if (tenancy)` or `#if (tenancy && postgres)` region. `(!tenancy)` is ready for the feature folders the later children add
- [x] `TemplateSmokeMatrix` has an explicit tenancy-on variant. `SmokeDefault` still passes no extra arguments
- [x] When that symbol and that variant exist, replace the pending status in `skills/tw-tenancy/SKILL.md` with the availability `.template.config/template.json` and `TemplateSmokeMatrix` actually have. Check the generated app's copy of the skill against those template options
- [x] Absent or blank tenant context fails closed on a tenant endpoint. A single-tenant generation has no organization column, no switcher, and no tenant filter
- [x] The HTML document's tenant is `/o/{slug}/...` or a verified hostname mapped to one organization. An unverified `Host` is ignored. When both are present they must name the same organization. A disagreement, or a slug that names no organization, is rejected before HTML is rendered and before tenant data is loaded. Brand document URLs and that document's base href include the same tenant
- [x] A verified hostname for organization A and `/o/{slug}` for A resolve the document tenant to A
- [x] A verified hostname for organization A and `/o/{slug}` for B are rejected before HTML is rendered and before tenant data is loaded
- [x] `/o/{slug}` that names no organization is rejected before HTML is rendered and before tenant data is loaded, including when the `Host` is a verified hostname for another organization
- [x] `/api/...` and gRPC take the organization id the caller sends. Authorize it through a membership port that returns no row until task 729-002 registers a store. Do not compare the id to the URL path and do not read `Referer`
- [x] A cookie and `localStorage` are not the authority. `FormDraftState` keys include the organization id before a draft is stored for a tenant page. `BrandThemeScript` may keep the shared light/dark mode and does not write a tenant seed into `fluentui-blazor:theme-settings`
- [x] When `AgentTokenGrant` carries an organization id, the handler sets the context from the grant. A grant without one fails tenant endpoints. A request header cannot widen the grant. The database column is task 729-005
- [x] A background payload carries the organization id. Do not add a queue (task 728). One origin has one installed manifest. A verified host is the install that belongs to one organization

## Notes

View As stays task 730. Membership rows and the platform-role boundary are task 729-002. The PostgreSQL membership discovery function is task 729-003.
