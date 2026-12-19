## Goal (implementer restatement)

Port the principal role and scope rows to Ramani rows

Model `PrincipalRoleAssignment` (`features/admin/principals/`) and `PrincipalAgentScopeGrant` (`platform/authorization/`) as «Row»s with composite keys `(PrincipalId, RoleId)` and `(PrincipalId, Scope)`. They stay host-owned joins: not part of the packaged Principal, no foreign key, written by their replace-set stores.
The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.
Propagation: required

- One model holder per row, each in its row's folder and in the row's namespace (the namespaces avoid TWA0009 today; keep them). 638-001 generates the row and its configuration in the holder namespace. `PrincipalAgentScopeGrant` and its configuration already share `TimeWarp.Architecture.Authorization`. `PrincipalRoleAssignment`'s configuration moves from `TimeWarp.Architecture.Features.Admin.Principals.Infrastructure` to the row's namespace `TimeWarp.Architecture.Features`. Nothing names that configuration type outside its file today; the global usings of web-server and web-infrastructure-tests stay because the role store lives in that namespace.
- The rows have public setters today and the stores build them with object initializers. The generated constructor is private (638-001), so each hand-written partial adds `Create(PrincipalId, RoleId)` and `Create(PrincipalId, string scope)`, and `ef-principal-role-store-infrastructure.cs` and `ef-principal-agent-scope-store-infrastructure.cs` call them. Same tables, keys, and `Scope` max length 64.
- A test asserts the generated row and configuration full names, and a store test writes and reads each row through the factory.
- The generated configurations replace the two hand-written ones and keep `TableName` and `SchemaName`.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).
- Two models and their partials
- Store call sites use the generated constructor
- Pending-model check and existing tests
- Goldens committed; Design regions reconciled

## Session

- Fix pass 2 addresses M1 by removing the two obsolete PostgreSQL exclusions.

Implementer walk on the claimed 638-007 branch.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T06:27:53Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session aab764d1-e2a4-4082-9b07-1bcc34e572f4, max-turns 120, artifacts verdict.json — 2026-12-19T06:30:25Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-19T06:37:27Z

## Member comparison

Compared the former infrastructure rows and configurations with the generated goldens and factory partials. Both rows move to web-domain and retain their full names, sealed classes, typed public getters and auto-property backing fields. Each implicit public parameterless constructor becomes a private constructor taking both key values in order. Setters become private and each public Create supplies both values. Neither row had or gained a Version member, base entity, navigation or foreign key.

The generated scope mapping uses a public ScopeMaxLength constant for the existing 64-character limit. The configurations retain public Configure, SchemaName and TableName. Only the role configuration changes namespace, to TimeWarp.Architecture.Features. The RoleId conversion is now explicit and uses the same Guid representation as the typed ID convention. The model uses Admin.Roles.RoleId because the short name did not bind in the Features namespace (TWE021).

## Results

Ramani now generates the two host-owned principal joins and their EF configurations. The replace-set stores construct assignments and scope grants through factories. PostgreSQL round trips confirm that a fresh context can read both sets, and EF reports no schema change. The aggregate guide lists both rows among the completed ports. The PostgreSQL-off template no longer excludes the two deleted EF configuration files.

### How to validate

Smoke with the following commands. Expect both models to build without diagnostics, the generated types to match their holder namespaces, and both stores to preserve the written grants across contexts.

- `./bin/dev regenerate-generated` wrote four goldens for the two models.
- `./bin/dev build` passed with zero warnings and errors after fixing TWA0023 in the definition test.
- `./bin/dev test tests/container-apps/web/web-domain-tests/domain-model/principal-grant-model-definition-tests.cs tests/container-apps/web/web-infrastructure-tests/ef-principal-role-store-tests.cs tests/container-apps/web/web-infrastructure-tests/postgres-connection-recovery-tests.cs` passed. These project tests have no standalone JARIBU_MULTI guard. The CLI ran the selected classes with no skips.
  - `principal-grant-model-definition-tests.cs` passed 1 test.
  - `ef-principal-role-store-tests.cs` passed 6 tests.
  - `postgres-connection-recovery-tests.cs` passed 4 tests.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` reported no changes since the last migration. The short -c option selected Debug, so the successful run used the full configuration option.
- `./bin/dev lint-skills` passed.
- `./bin/dev check-version` passed.
- `./bin/dev template-smoke` passed for SmokeDefault, including the generated CLI build and standalone tests.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Fix pass 2 (M1)

- `./bin/dev build` passed with zero warnings and errors.
- Compared the parsed template with the previous revision using Python and checked its literal exclusions against `git ls-files`. Only the two absent paths were removed from `(!postgres)`. All 85 remaining literal paths matched tracked files. Generated output is unchanged.
- This pass changed no tests and M1 named no test file.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review disposition

- Rounds: 2, effort 1, roster `general` (reviewer-claude, claude-opus-5-5).
- Final counts: bug 0, suggestion 1 fixed (M1), nit 0; 0 open.
- Disposition: clean. M1 (two stale `(!postgres)` exclusions in `.template.config/template.json`) was fixed in 59dbb2da6.
- Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/round-2/verdict.json` (host-written).

## Review

- Round 1: Blocked — open M1
- Round 2: Done
