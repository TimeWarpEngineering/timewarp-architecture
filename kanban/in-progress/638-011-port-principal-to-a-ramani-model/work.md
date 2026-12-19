## Goal (implementer restatement)


Model `Principal` (`libraries/timewarp-identity/principals/principal.cs`) in `timewarp-identity`
and generate its structure. Behavior stays hand-written. It has the fewest gaps of the three
library types, so it goes first and proves 638-004.

The library types stay non-root «Entity» classes, off `IAggregateRoot`: the principal and
site-settings stores own `Version`, and a root would be bumped again by `AggregateDbContext`.
`Version` comes from `Entity<TId>` as it does today, and the model sets 638-004's store-owned
version switch so the generated constructor passes the stored version to `base(id, version)`. The host's hand-written EF configuration in
the web app keeps mapping the type, so the generated structure must keep every member it binds.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required


- Model holder in `principals/`, generated into `TimeWarp.Identity` (638-004). «Entity», «Id»
  `PrincipalId`. `PrincipalKind` and `CreatedAt` are `ReadOnly`. `MergedIntoPrincipalId` is an
  optional `PrincipalId`. `IsActive` and `IsFundedAndActive` are derived members with bodies on
  the partial.
- The package's public members do not change. Compare the public API of `TimeWarp.Identity`
  before and after and record the result.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- Version: tests round-trip a nonzero `Version` through `Snapshot` and the in-memory principal store, and an
  update from a stale copy is refused. Use the existing store contract tests where they already
  cover this and name them.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).


- Model and hand-written partial in the library
- Public API unchanged
- Host mapping, pending-model check and existing tests
- Golden committed; Design region reconciled

## Session

Implementing 638-011 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T09:59:01Z
- Review oracle: Claude Opus 5.5 (claude-opus-5-5), round 1, effort 2, roster `general`, Done with disposition clean, 2026-12-19
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2fa0854f-2a84-4ca9-bcd7-2edb26e451ac, max-turns 120, artifacts verdict.json — 2026-12-19T10:01:01Z

## Results

PrincipalsModel now generates Principal’s private constructor and stored properties in TimeWarp.Identity. The partial keeps creation, trust, merge and snapshot behavior. The generated entity passes the stored version to its base and stays off IAggregateRoot, so the store advances the version once. The host EF configuration and public API are unchanged. The checked-in golden and aggregate skill reflect the library port.

### How to validate

- Smoke with `./bin/dev regenerate-generated`. Expect the non-root entity under `goldens/domain-model/principals/principal.g.cs`. Passed with the trailing version forwarded to `base(id, version)`.
- `./bin/dev build` passed with zero warnings and errors.
- Smoke with `./bin/dev test tests/libraries/timewarp-identity-tests/{principals-model-definition,principal,principal-fingerprint,in-memory-principal-store-contract}-tests.cs tests/container-apps/web/web-infrastructure-tests/{identity-model-mapping,ef-principal-store-contract}-tests.cs`. Expect model constraints, domain behavior, host mapping and both store contracts to pass. All 34 classes passed in one invocation. These are project tests without standalone JARIBU_MULTI guards.
  - `principals-model-definition-tests.cs` passed Definition() and the single private constructor with all eight parameter names in order.
  - `principal-tests.cs` passed creation at version zero and behavior tests.
  - `principal-fingerprint-tests.cs` passed.
  - `in-memory-principal-store-contract-tests.cs` passed including `Add_of_nonzero_version_snapshot_persists_that_version` (version 1 through Snapshot on add and read) and `Conflicting_update_throws_with_expected_and_actual_versions` (stale update refused).
  - `identity-model-mapping-tests.cs` passed against the existing host configuration.
  - `ef-principal-store-contract-tests.cs` passed the same shared contracts on PostgreSQL.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` found no changes since the last migration.
- `apicompat -l <baseline>/timewarp-identity.dll -r <ported>/timewarp-identity.dll --strict-mode` passed for the whole Release assembly saved before editing and rebuilt after the port. ILSpy `-il -t TimeWarp.Identity.Principal` showed identical sets of 37 method, property and field declarations, including the private constructor and six backing fields. The generated id parameter drops the analyzer-only TypeStemIdentifier attribute. EF binds the same id name and type. No mapping or constant changed.
- `./bin/dev lint-skills` passed.
- `./bin/dev check-version` passed for all packages.
- `./bin/dev template-smoke` passed the default generated app checks.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review

- Round 1 at effort 2 with the `general` roster ran over commit 255180ad6. It found no issues: 0 bug, 0 suggestion, 0 nit. Disposition: clean.
- The host writes the round files from the review answer: `review/review-framework.md` and `review/round-1/` (`general.md`, `merged.md`, `verdict.json`).

## Review

- Round 1: Done
