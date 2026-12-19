## Goal (implementer restatement)

Model `Credential` (`libraries/timewarp-identity/credentials/credential.cs`) in `timewarp-identity` and generate its structure. Behavior stays hand-written.
The library types stay non-root «Entity» classes, off `IAggregateRoot`: the principal and site-settings stores own `Version`, and a root would be bumped again by `AggregateDbContext`. `Version` comes from `Entity<TId>` as it does today, and the model sets 638-004's store-owned version switch so the generated constructor passes the stored version to `base(id, version)`. The host's hand-written EF configuration in the web app keeps mapping the type, so the generated structure must keep every member it binds.
The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.
Propagation: required
- `Handle` and `PublicMaterial` are copy-on-get over `HandleField` and `PublicMaterialField`   (638-002); the host mapping binds those field names.
- `RegisteredWith` keeps its shape (638-005) and the private scalar members the host maps.   `Fingerprint` and `IsRevoked` are derived. `CredentialType`, `CreatedAt` and `Label` are   `ReadOnly`. Nickname and account hint keep their max-length constants under the names the host   configuration reads, or this task renames them everywhere once.
- The package's public members do not change. Compare the public API before and after.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- Version: tests round-trip a nonzero `Version` through `Snapshot` and the in-memory principal store (it holds credentials), and an   update from a stale copy is refused. Use the existing store contract tests where they already   cover this and name them.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).

## Session

2026-12-19 — Implementing 638-012 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T10:41:30Z
- Review oracle: round 1, effort 2, roster general, reviewer claude (Opus 5.5), reviewed 5db6a8dfb6f090bd10b6a899697cb2e071e3995d — 2026-12-19
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session bf026600-d846-40bc-85d6-6b1425847a98, max-turns 120, artifacts verdict.json — 2026-12-19T10:44:40Z

## Results

Ramani now generates Credential as a non-root identity entity with store-owned Version and defensive binary getters. The hand-written partial keeps the lifecycle rules, snapshot logic and private EF constructor. The host still binds the same columns, fields and length constants. The public package API and database schema are unchanged.

### How to validate

- Smoke with `./bin/dev regenerate-generated`. Expect the committed `goldens/domain-model/credentials/credential.g.cs` with a private constructor forwarding `base(id, version)`. Passed.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- Smoke with `./bin/dev test tests/libraries/timewarp-identity-tests/{credentials-model-definition,credential,credential-nickname,credential-last-used,credential-id,credential-usage-recorder,entra-account-store,in-memory-principal-store-contract}-tests.cs tests/container-apps/web/web-infrastructure-tests/{identity-model-mapping,ef-principal-store-contract}-tests.cs`. Expect both stores to preserve registration and reject stale writes. All 43 selected classes passed together. These are project tests without standalone JARIBU_MULTI guards.
  - `credentials-model-definition-tests.cs` passed Definition(), private construction and EF parameter names, Snapshot(7) through the in-memory store, update to 8 and stale rejection.
  - `credential-tests.cs` passed creation, defensive copying and lifecycle tests.
  - `credential-nickname-tests.cs` passed nickname and registration checks.
  - `credential-last-used-tests.cs` passed timestamp checks.
  - `credential-id-tests.cs` passed typed identity checks.
  - `credential-usage-recorder-tests.cs` passed usage persistence checks.
  - `entra-account-store-tests.cs` passed restore and unique handle checks.
  - `in-memory-principal-store-contract-tests.cs` passed including `Nickname_and_registered_with_round_trip_through_update`, `Credential_byte_arrays_are_independent_across_snapshots` and `Stale_update_after_revoke_throws_and_store_stays_revoked`.
  - `identity-model-mapping-tests.cs` passed the existing host mapping checks.
  - `ef-principal-store-contract-tests.cs` passed the same store contracts on PostgreSQL.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` found no changes since the last migration.
- `apicompat -l <before>/timewarp-identity.dll -r <after>/timewarp-identity.dll --strict-mode` passed for the Release assembly saved before the port and rebuilt afterward. Compared `ilspycmd -il -t TimeWarp.Identity.Credential` output for both assemblies. The original private scalar constructor, HandleField, PublicMaterialField, MaxNicknameLength and MaxAccountHintLength remain. The generated private overload takes RegisteredWith. Its three private EF projections read the immutable record directly, eliminating three compiler-generated backing fields that the host never names. Create and Snapshot still copy both arrays.
- `./bin/dev lint-skills` passed.
- `./bin/dev check-version` passed.
- `./bin/dev template-smoke` passed the default generated app checks.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review disposition

- Rounds: 1 (effort 2, roster `general`). Paths: `review/review-framework.md`, `review/round-1/` (host-rendered `general.md`, `merged.md`, `verdict.json`).
- Final counts: bug 0, suggestion 0, nit 1 (`wontfix`). Open: 0.
- Disposition: `accepted-exceptions`. M1 (nit, `skills/tw-aggregate-pattern/SKILL.md`): the "not modelled yet" wording for `SiteSettings` was replaced by "Task 638-013 covers the remaining identity entity", and a blank line splits the modelled-types list. Wontfix because 638-013 rewrites this paragraph when it ports `SiteSettings`.
- No misread: the implementer restatement matches `task.md`.

## Review

- Round 1: Done
