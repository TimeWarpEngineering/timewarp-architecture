## Goal (implementer restatement)

Emit a row foreign key and a check constraint.

- A «Row» can name a required one-to-one foreign key from its key to another modelled class's table, with a delete behavior. The consumer shape is `profile-avatar-entity-type-configuration-infrastructure.cs`: `HasOne<Profile>().WithOne()`, `HasForeignKey<ProfileAvatar>(ProfileId)`, `OnDelete(DeleteBehavior.Cascade)`. No navigation property is generated on either side.
- A class can name a check constraint (name and SQL) that the configuration emits with `ToTable(..., table => table.HasCheckConstraint(name, sql))`. The consumer is `CreditBalance`.
- Tests assert the generated configuration text for both. Move check constraints out of *Not expressible* in `skills/tw-aggregate-pattern`. Run `dev lint-skills`.
- Generators live in `source/analyzers/timewarp-architecture-analyzers/generators/`. The profile is `source/container-apps/web/platform/domain-model/domain-profile-model.cs`; `timewarp-identity` compiles a copy of it (`CompileDomainProfile` in `timewarp-identity.csproj`), so the profile file stays the one source.

- Propagation required.

## Session

2026-12-19, Codex implementer, uncapped, claimed task 638-003.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T03:46:32Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 610dc11c-623d-46bc-a26b-61baf666e43f, max-turns 80, artifacts verdict.json — 2026-12-19T03:48:31Z

## Results

The shared domain profile now lets a row use its key for a required one-to-one relationship without navigation properties. The generator checks principal key types and emits the selected delete behavior. Rows and aggregate roots can declare a named SQL check on their table. The skill and analyzer tests cover the ProfileAvatar and CreditBalance shapes. Consumer ports remain with the dependent tasks.

### How to validate

- Smoke with `./bin/dev build`. Passed with zero warnings and errors.
- Run `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-row-tests.cs`. Passed through the project filter. This file has no standalone JARIBU_MULTI guard and also runs in CI.
- Expect the generated configuration to compile with a required cascading ProfileAvatar foreign key, no navigations and the quoted Balance check. Missing or incompatible principals and empty check names raise TWE021.
- Run `./bin/dev lint-skills`. All 17 skills and both eval files passed.
- Run `ganda repo audit --fix`. All 47 checks passed with zero warnings.

### Review disposition

- Round 1, effort 1, roster `general` (review oracle, Claude Opus 5.5), head `b5ebe9fa0`.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: `clean`.
- Paths: `review/review-framework.md`, `review/round-1/` (host-rendered from the oracle answer).

## Review

- Round 1: Done
