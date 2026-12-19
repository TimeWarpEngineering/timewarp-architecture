## Goal (implementer restatement)

Model `SiteSettings` (`libraries/timewarp-identity/settings/site-settings.cs`) in `timewarp-identity` and generate its structure. Behavior stays hand-written, including the singleton id.
The library types stay non-root «Entity» classes, off `IAggregateRoot`: the principal and site-settings stores own `Version`, and a root would be bumped again by `AggregateDbContext`. `Version` comes from `Entity<TId>` as it does today, and the model sets 638-004's store-owned version switch so the generated constructor passes the stored version to `base(id, version)`. The host's hand-written EF configuration in the web app keeps mapping the type, so the generated structure must keep every member it binds.
The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.
Propagation: required
- `EntraAcceptedTenants` is a many-valued `EntraAcceptedTenant` attribute (638-005). `AuthenticationSetupIntendedItemIds` is a many-valued string. The host keeps their jsonb converters, comparers and `'[]'::jsonb` defaults, and the other column defaults.
- `SingletonSiteSettingsId` and the assistant-name and scope-instruction rules stay hand-written.
- The package's public members do not change. Compare the public API before and after.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- Version: tests round-trip a nonzero `Version` through `Snapshot` and the in-memory site-settings store, and an update from a stale copy is refused. Use the existing store contract tests where they already cover this and name them.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).
- Model and hand-written partial in the library
- List attributes generated; host mapping unchanged
- Public API unchanged; pending-model check and existing tests
- Golden committed; Design region reconciled

## Session

Implementing 638-013 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T11:12:31Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5d54bdb1-9966-47f7-a190-398e15456e71, max-turns 120, artifacts verdict.json — 2026-12-19T11:14:37Z

## Results

Ramani generates SiteSettings as a non-root identity entity. Its private constructor forwards the stored version to Entity, and the hand-written partial retains the singleton id, snapshots and policy rules. The web host still maps both lists with the same jsonb converters, comparers and defaults. The package API and database schema are unchanged.

### How to validate

- Smoke with `./bin/dev regenerate-generated`. Expect `goldens/domain-model/site-settings/site-settings.g.cs` with both IReadOnlyList properties and `base(id, version)`. Passed.
- `./bin/dev build` passed with zero warnings and errors after correcting the constructorInfo local name.
- `./bin/dev test tests/libraries/timewarp-identity-tests/*site-settings*tests.cs tests/container-apps/web/web-infrastructure-tests/{identity-model-mapping,ef-site-settings-store}-tests.cs` passed all seven classes. These project tests have no standalone JARIBU_MULTI guard. Expect nonzero versions to survive reads and stale saves to fail.
  - `site-settings-model-definition-tests.cs` passed Definition() and the private constructor parameter checks.
  - `in-memory-site-settings-store-tests.cs` passed Update_Should_Advance_Version with Snapshot(7), read at 7 and update to 8, and Stale_Update_Should_Throw_And_Leave_Store.
  - `site-settings-assistant-name-tests.cs` passed name rules.
  - `site-settings-assistant-scope-tests.cs` passed scope rules.
  - `site-settings-tenant-acceptance-tests.cs` passed tenant policy checks.
  - `identity-model-mapping-tests.cs` passed host mapping checks.
  - `ef-site-settings-store-tests.cs` passed Round_Trip.Add_get_update_concurrency.
- `apicompat -l <before>/timewarp-identity.dll -r <after>/timewarp-identity.dll --strict-mode` passed on Release assemblies saved before and after generation. Sorted member declarations from `ilspycmd -il -t TimeWarp.Identity.SiteSettings` matched, including all 14 backing fields. The generated private constructor keeps all 15 parameters in order. The handwritten id parameter's TypeStemIdentifier analyzer annotation is unnecessary in generated code. Host configuration has no diff.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` reported no changes since the last migration.
- `./bin/dev check-version` passed.
- `./bin/dev lint-skills` passed.
- `./bin/dev template-smoke` passed for the default generated app.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review

- Round 1, effort 2, roster `general` (review oracle, claude-opus-5-5). Reviewed commit 57a3198b3 (task commit a09df3d33).
- Counts: 0 bug, 0 suggestion, 0 nit. 0 open.
- Disposition: clean. Paths: `review/review-framework.md`, `review/round-1/` (host-written).

## Review

- Round 1: Done
