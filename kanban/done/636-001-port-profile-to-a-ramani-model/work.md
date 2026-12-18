## Goal (implementer restatement)

Move Profile's structure onto a Ramani class model and generate it the way Role is generated. Behavior stays hand-written. This is the first port because the current generators can emit a scalar aggregate. No generator task blocks it.
The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), folded in on 636. Role stays the golden. Profile is not a second pattern.
Propagation: required

- Add `profiles-model.cs` in `source/container-apps/web/features/profile/`, slice namespace, `sharedLayers`, `.Records(RecordEmission.Off)`, `.ApplyProfile<DomainModel.DomainProfile>()`. Stereotypes follow Role: «AggregateRoot» (table and schema `profiles`), one «Id» named `Id` of type `ProfileId`, «Column» for the scalar attributes.
- `profile-domain.cs` becomes the hand-written partial: `Create`, named mutations, and the nested private `Invariants`. No base list on that partial. Do not change behavior.
- The generated configuration replaces `profile-entity-type-configuration-infrastructure.cs` and keeps `public const string SchemaName`. `ProfileAvatarEntityTypeConfiguration` reads `ProfileEntityTypeConfiguration.SchemaName`. A missing constant breaks that file. Same table, schema, and columns.
- Length constants. The emitter names a constant `<Attribute>MaxLength` when a class has more than one max length (`domain-model-emitter.cs`, `MaxLengthConstant`). DisplayName and Email become `DisplayNameMaxLength` and `EmailMaxLength`. Update every domain reference in this change. Do not leave `MaxDisplayNameLength` or `MaxEmailLength` beside the generated names. Contract validators duplicate the numeric literals and must not reference domain. The numbers stay 100 and the existing email cap.
- `Version` stays a concurrency token because Profile is `IAggregateRoot`. `AggregateDbContext` supplies that. The aggregate mapping does not call `.IsConcurrencyToken()`.
- Do not model `ProfileAvatar`. It stays a plain row.
- Proof, from the skill: no member diff on the root or the configuration except the constant rename this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing Profile tests pass. `has-pending-model-changes` proves the store model. It does not prove constructor accessibility or that `Version` is a concurrency token. Say which of those this port checked. Add a test that calls `ProfilesModel.Definition()`. Run `dev regenerate-generated` and commit `goldens/domain-model/profiles/`.
- Reconcile the Profile Design regions with the model once it exists. Comments stay inside Purpose, Design, and Open Questions, with no task number and no since/until dating (TWA0054).

- `profiles-model.cs` and hand-written behavior partial
- Generated configuration keeps `SchemaName`; avatar still compiles
- Length constants renamed once, contracts keep the same numbers
- Pending-model check, `Version` still a concurrency token, existing tests
- Golden committed; Design regions reconciled

## Session

2026-12-18 • Implementing the Profile port in the claimed 636-001 worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T08:05:44Z
- Review round 1: review oracle (claude, Opus 5.5), effort 2, roster general, session id not exposed in print mode. One open finding: M1 (suggestion), the stale `template.json` exclusion. A fix pass was requested. Files: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 009d5b8e-f518-400b-9a03-4341dd8b035e, max-turns 120, artifacts general.md, merged.md — 2026-12-18T08:08:42Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-18T08:14:18Z
- Review round 2: review oracle (claude, Opus 5.5), effort 1, roster general, session id not exposed in print mode. Scope 149292797..b440a3f75. M1 is fixed and there are no new findings. Disposition clean. Files: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- The entity emitter included every stored attribute in the constructor. That would add Email and Notifications to the private constructor. The new opt-in Column.OmitFromConstructor facet preserves the original five parameters and leaves both properties mapped. TWE021 rejects its use on value objects and required reference types.
- ProfileId lives under the slice's Domain namespace. Qualifying the type as Domain.ProfileId lets both projects bind it without changing slice rules, global imports, or the typed id.
- The contract validators retain independent limits of 100 and 254. The domain and EF mapping use the generated constants. ProfileAvatar remains a separate row.
- Compared both generated files with the original declarations. Profile retains its base, interface, six private-set properties, private constructor parameter names and types, factories, methods, static sets and nested validator. Only the two length constant names changed. The generated constructor needs no TypeStemIdentifier analyzer marker. The configuration retains SchemaName, TableName and Configure. EF infers required Notifications from bool. AggregateDbContext sets Version concurrency and the generated mapping pins property access.

## Results

Profile now uses a Ramani model for its structure and EF mapping. The factories, mutations and invariants remain hand-written. An opt-in column setting keeps Email and Notifications out of the private constructor without dropping them from persistence. The avatar row still shares the profiles schema. No database migration is needed.

### How to validate

- Smoke with `./bin/dev build`. Passed with zero errors and warnings. Expect the avatar mapping to compile against the generated SchemaName.
- Smoke with `./bin/dev test --no-build --max-parallel 1` followed by all files below in one invocation. Passed 21 groups, zero failures. The CLI ran project tests through their projects and standalone runfiles through Jaribu.
  - `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs` passed. Expect TWE021 for an omitted required string and unchanged generator fixtures.
  - `tests/container-apps/web/web-domain-tests/domain-model/profiles-model-definition-tests.cs` passed. Expect no Ramani diagnostics and one private five-parameter constructor.
  - `tests/container-apps/web/web-domain-tests/profile-tests.cs` passed. Expect unchanged factories, length checks and mutations.
  - `tests/container-apps/web/web-domain-tests/profile-id-tests.cs` passed. Expect typed id creation and JSON conversion.
  - `tests/container-apps/web/web-infrastructure-tests/profile-model-mapping-tests.cs` passed. Expect required Notifications, nullable Email and a Version concurrency token with property access.
  - `tests/container-apps/web/web-infrastructure-tests/profile-postgres-persistence-tests.cs` passed. Expect live PostgreSQL round trips, optimistic concurrency and avatar cascade.
  - `source/container-apps/web/features/profile/profile-avatar-tests.cs` passed. Expect avatar validation.
  - `source/container-apps/web/features/profile/get-profile/get-profile-tests.cs` passed. Expect profile retrieval.
  - `source/container-apps/web/features/profile/update-profile/update-profile-tests.cs` passed. Expect profile updates.
  - `tests/container-apps/web/web-server-integration-tests/features/profile/get-profile-session-tests.cs` passed. Expect session-scoped profile reads.
  - `tests/container-apps/web/web-server-integration-tests/features/profile/update-profile-session-tests.cs` passed. Expect session-scoped profile writes.
  - `tests/container-apps/web/web-server-integration-tests/features/profile/profile-avatar-endpoint-tests.cs` passed. Expect avatar endpoint behavior.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` passed. Expect no changes since the last migration.
- `./bin/dev regenerate-generated` passed. Expect only the two new files in `goldens/domain-model/profiles/` and no changes to Role or FeedbackAttachment.
- `./bin/dev check-version` passed. Expect the source prerelease to be ahead of the published packages.
- `./bin/dev lint-skills` passed. Expect valid skill specifications.
- `./bin/dev template-smoke` passed. Expect the generated default app to build and its standalone and aggregated tests to pass.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Round 1 fix validation

- M1 removed the obsolete Profile mapping path from the `(!postgres)` exclusions. The file no longer exists, so generated output is unchanged.
- `./bin/dev build` passed with zero errors and warnings.
- Smoke by parsing both revisions of `.template.config/template.json` and removing the deleted path from the prior exclusion list. Expect equal JSON objects. This comparison passed and `git grep` found no remaining references outside kanban. No test file was changed or named in M1.
- `ganda repo audit --fix` passed with 46 checks passed, zero failures and one informational warning for the separate live task 636-006.

### Review disposition

- Rounds: 2, with a general reviewer each time. Round 1 ran at effort 2 and round 2 at effort 1.
- Final counts: bug 0, suggestion 1 fixed (M1), nit 0. 0 open, 0 wontfix.
- Disposition: clean.
- Files: `review/review-framework.md`, `review/round-2/merged.md` (last merged), `review/disposition.md`.
