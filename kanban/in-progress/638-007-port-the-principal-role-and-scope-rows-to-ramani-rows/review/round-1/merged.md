# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: f448f00c68f7dd51d8985cd9c738fc3f0a6b9aa0..1687d2b8aa2dc502a62bfa9cd6b8a3078fce1823
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: .template.config/template.json:148

Opportunity (deletion). This change deleted source/container-apps/web/features/admin/principals/principal-role-assignment-entity-type-configuration-infrastructure.cs and source/container-apps/web/platform/authorization/principal-agent-scope-grant-entity-type-configuration-infrastructure.cs, but the (!postgres) exclude list in .template.config/template.json still names both, at lines 148 and 157. Trigger (produced): the tree as committed. Impact: two exclusions that match nothing. The postgres-off EF gating now lives in web-infrastructure.csproj (EnableEntityTypeConfigurationGeneration under #if postgres), so these entries point a reader at files that no longer exist and at a mechanism that no longer applies. Fix: delete both lines. This matches the precedent in 83b47b529 'fix(template): remove obsolete Profile mapping exclusion'. Recurrence: a dev-cli test that fails when a non-glob template.json exclude path matches no tracked file.

## Reviewer summary

I reviewed task 638-007 at 1687d2b8a (product commit b07a39c62, base f448f00c6) against task.md and the implementer's Goal restatement. The restatement matches the task word for word, so I recorded no misread.

What the change does: it adds two Ramani holders, PrincipalRoleAssignmentsModel (in TimeWarp.Architecture.Features) and PrincipalAgentScopeGrantsModel (in TimeWarp.Architecture.Authorization). It renames the row partials from -infrastructure to -domain. Each partial now has a Create factory over the generated private constructor, and both replace-set stores call that factory. The two hand-written EF configurations are deleted. The four goldens under goldens/domain-model are committed and are picked up by the header-based discovery in generated-domain-models.cs. The tests cover what the task asks for: a Definition() test, a test of the full names of the rows and their configurations, and a cross-context Postgres round trip for both stores.

Checks against the generated output:
- Tables, schemas, composite keys and the Scope max length of 64 are unchanged.
- RoleId now has an explicit Guid conversion.
- The dropped IsRequired calls on value-type key columns are a no-op.
- The global usings in web-server and web-infrastructure-tests stay, as the task requires.
- With postgres off, web-infrastructure.csproj sets EnableEntityTypeConfigurationGeneration only under `#if postgres`, so a generated app gets the rows but no EF configuration.
- work.md's Member comparison covers constructor accessibility, public members and Version handling. Both Design regions name their model holder.

The implementer's record covers regenerate-generated, a clean build, the targeted tests (1, 6 and 4 passing), has-pending-model-changes reporting no changes, lint-skills, check-version, the default template-smoke and the audit. As the contract says, I ran no build, test, audit or hook. My only commands were read-only git and rg.

One finding, M1 (open): .template.config/template.json still lists the two deleted configuration files in its postgres-off exclude list. The fix is to delete those two lines. The 64 literal is duplicated between the issuance validator and the model, but that was already true before this change, so I did not raise it.

## Reviewer detail

fix pass needed for open findings M1
