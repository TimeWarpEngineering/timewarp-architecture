## Goal (implementer restatement)

Model `ProfileAvatar` (`features/profile/profile-avatar-infrastructure.cs`) as a «Row» keyed by `ProfileId`, with the one-to-one cascade foreign key to the profile table and `Bytes` as `bytea`. It stays a row of its own, not part of the Profile aggregate: the avatar store upserts it on its own, and a profile read does not load the bytes.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

- Model holder in the profile slice. Content type and hash lengths keep their numbers; keep one source for them (today `ProfileAvatarRules`).
- `Replace` and the text checks stay on the hand-written partial.
- The public constructor becomes the generated private constructor (638-001). The hand-written partial adds `Create(ProfileId, string contentType, string hash, byte[] bytes, DateTimeOffset updatedAtUtc)`, which keeps the null-bytes check and `RequireText`, and `ef-profile-avatar-store-infrastructure.cs` calls it instead of `new(...)`. The row and its configuration stay in `TimeWarp.Architecture.Features.Profiles.Infrastructure` (the holder namespace).
- Tests: `profile-avatar-tests.cs` covers `Create`'s checks, and `profile-postgres-persistence-tests.cs` still writes and reads an avatar.
- The generated configuration replaces the hand-written one: same table, `ProfileEntityTypeConfiguration.SchemaName`, key, cascade foreign key (638-003) and `bytea` column (638-002).
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).

- Model and partial
- Generated configuration with the cascade foreign key
- Pending-model check and avatar tests
- Golden committed; Design region reconciled

## Session

2026-12-19 · Implemented 638-010 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T09:01:41Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 77ab2d4d-2277-4156-8e40-47c1b4a0fe02, max-turns 120, artifacts verdict.json — 2026-12-19T09:04:40Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-19T09:15:48Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-19T09:22:58Z

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Blocked — open M4
- Round 3: Done
## Notes

- The generator resolves a shared-key principal inside one model. ProfilesModel now owns both definitions. UsePrincipalMapping opts into the aggregate configuration's namespace and schema and keeps length facets off the public row API. A mismatched schema fails generation.
- The partial compiles in web-domain alongside the generated row, including in a generated web app without Postgres. EF configuration generation still depends on Postgres. Removed the obsolete exclusions for the two old infrastructure files.
- TWA0009 treated Profiles.Infrastructure and Profiles.Domain as separate same-assembly slices. Moved ProfileId into web-ids, keeping its fully qualified name. ProfileAvatarLimits in that shared project supplies both the contract constants and model facets. Consumers referencing the previous assemblies directly must rebuild.
- Compared both profiles/avatar goldens with the original sources. The five constructor parameter names, types and order are unchanged. The constructor is now private and Create validates input. ProfileId remains get-only, the other four properties retain private setters, and Replace and RequireText remain on the partial. No named backing fields or Version existed or were added. TableName and Configure remain public with the original signatures. EF infers required UpdatedAtUtc from its non-nullable DateTimeOffset.

## Results

ProfilesModel now generates the standalone ProfileAvatar row and its EF mapping. The avatar store validates inserts through Create and continues to replace bytes independently of profile reads. The shared primary key cascades deletes from Profile, and the PostgreSQL schema stays unchanged. The opt-in generator behavior keeps the row beside the principal configuration. ProfileId and the shared length limits now compile in web-ids.

### How to validate

- Smoke with `./bin/dev build`. Expect zero warnings and errors. Passed after resolving the identifier, slice boundary, import and var diagnostics.
- Smoke with one invocation of `./bin/dev test source/container-apps/web/features/profile/profile-avatar-tests.cs tests/container-apps/web/web-domain-tests/domain-model/profiles-model-definition-tests.cs tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-row-tests.cs tests/container-apps/web/web-infrastructure-tests/profile-postgres-persistence-tests.cs tests/container-apps/web/web-infrastructure-tests/profile-model-mapping-tests.cs`. Expect the following five files to pass. The last four are project tests without standalone guards.
  - `profile-avatar-tests.cs` passed 6 cases including Create argument checks.
  - `profiles-model-definition-tests.cs` passed 2 cases including Definition().
  - `domain-model-row-tests.cs` passed 6 cases including shared mapping and refusal of a different schema.
  - `profile-postgres-persistence-tests.cs` passed 6 cases including avatar write, read, replace and cascade delete.
  - `profile-model-mapping-tests.cs` passed 5 cases.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` reported no changes since the last migration.
- `./bin/dev regenerate-generated` wrote the two new profile-avatar goldens under `goldens/domain-model/profiles/`. Expect bytea, lengths 32 and 16, and a required one-to-one cascade.
- `./bin/dev lint-skills` passed after updating the ProfileId file reference.
- `./bin/dev template-smoke` passed the default app build, generated CLI, standalone checks and Jaribu suite.
- `ganda repo audit --fix` passed all 47 checks with zero warnings and no fixes.

#### Round 1 fixes

- M1 and M2 updated the modelled type list, the «Row» guidance and both emitter Design regions to explain the namespace, schema and length behavior of `UsePrincipalMapping`. No executable code or test files changed.
- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev lint-skills` passed.
- M3 smoke with `./bin/dev template-smoke --variant SmokeNoPostgres` passed. Expect the row and partial to compile without an EF mapping. In the generated app's Release output, `strings web-domain.pdb` showed both `ProfileAvatar.g.cs` and `profile-avatar-domain.cs`. The domain DLL contained ProfileAvatar and the infrastructure DLL and PDB contained no ProfileAvatarEntityTypeConfiguration.
- `ganda repo audit --fix` passed all 47 checks with zero warnings and no fixes.

#### Round 2 fix

- M4 moved FeedbackAttachmentBytes into the modelled list. Smoke by checking the entry against the feedback model, partial and EF blob store. Expect a standalone row with a validating Create factory and separate payload writes. Confirmed all three. This documentation change touched no tests and M4 named none.
- `./bin/dev build` passed with zero errors and warnings.
- `./bin/dev lint-skills` passed all 17 skills and both eval specs.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

#### Review disposition

- Rounds: 3. Roster: general (round 1–2 effort 2, round 3 effort 1). Reviewer: reviewer-claude (claude-opus-5-5).
- Final counts: 4 suggestions, all fixed (M1–M4). 0 bugs, 0 nits, 0 open, 0 wontfix.
- Disposition: clean.
- Paths: `review/review-framework.md`, `review/round-1/`, `review/round-2/`, `review/round-3/` (rendered by the host from this round's answer).
