# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f448f00c68f7dd51d8985cd9c738fc3f0a6b9aa0..1687d2b8aa2dc502a62bfa9cd6b8a3078fce1823
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: .template.config/template.json:148

Opportunity (deletion). This change deleted source/container-apps/web/features/admin/principals/principal-role-assignment-entity-type-configuration-infrastructure.cs and source/container-apps/web/platform/authorization/principal-agent-scope-grant-entity-type-configuration-infrastructure.cs, but the (!postgres) exclude list in .template.config/template.json still names both, at lines 148 and 157. Trigger (produced): the tree as committed. Impact: two exclusions that match nothing. The postgres-off EF gating now lives in web-infrastructure.csproj (EnableEntityTypeConfigurationGeneration under #if postgres), so these entries point a reader at files that no longer exist and at a mechanism that no longer applies. Fix: delete both lines. This matches the precedent in 83b47b529 'fix(template): remove obsolete Profile mapping exclusion'. Recurrence: a dev-cli test that fails when a non-glob template.json exclude path matches no tracked file.

## Reviewer notes

Scope: f448f00c6..1687d2b8a, product commit b07a39c62. Correctness: the generated rows keep the same full names, sealed classes, typed getters (setters now private) and key members as before, behind a private two-argument constructor and public Create factories. Both stores call those factories, and no other code builds these rows (checked with rg). The generated configurations keep TableName and SchemaName ('identity'; 'principal_roles' and 'principal_agent_scopes'), the composite keys and a Scope max length of 64. RoleId now has an explicit Guid conversion, and the implementer's has-pending-model-changes run reports no schema change. The role configuration moves to TimeWarp.Architecture.Features as the task names. The global usings for Admin.Principals.Infrastructure stay because EfPrincipalRoleStore still lives in that namespace. Template variants: web-domain generates the rows in every variant. web-infrastructure generates the EF configuration only under #if postgres, so a postgres-off app gets plain rows and no EF dependency. The definition test is not excluded and compiles in that variant, since Admin.Roles.RoleId survives postgres off. Tests: a Definition() test for both models, a full-name test for the rows and configurations, and a cross-context Postgres round trip of both stores through the factories. Goldens: four files under goldens/domain-model/principal-role-assignments and principal-agent-scope-grants, found by header in GeneratedDomainModels. Design regions name the model holders, and the skill's 'Which types are modelled' list moves both rows to modelled. Recorded gates in work.md cover build, the targeted tests, the pending-model check, lint-skills, check-version, the default template-smoke and the audit; I ran none of them. Conclusion: one open finding, M1, two stale template.json exclusions this change made obsolete. Duplicating the scope length 64 between the issuance validator and the model predates this change and is not raised.
