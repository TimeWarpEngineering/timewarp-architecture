## Goal (implementer restatement)

Emit binary and copy-on-get byte array attributes

- A `byte[]` attribute is emitted as a `byte[]` property and, on a «Row» or an aggregate root, mapped with `HasColumnType("bytea")`.
- A copy-on-get facet (a «Column» tag or a property stereotype; name it in the profile Design region) emits a private readonly `byte[]` backing field named by the model (Credential uses `HandleField` and `PublicMaterialField`), a getter that returns a copy, and constructor assignment of the field. Where the generator writes the EF configuration it maps the property with `HasField(<field>)` and `PropertyAccessMode.Field`. A non-root «Entity» gets no configuration, so the field name is what the host mapping binds.
- Tests assert the generated property, field and constructor for both facets, and the generated mapping text where a configuration is generated.
- Move copy-on-get `byte[]` out of *Not expressible* in `skills/tw-aggregate-pattern`. Run `dev lint-skills`.
- Generators live in `source/analyzers/timewarp-architecture-analyzers/generators/`. The profile is `source/container-apps/web/platform/domain-model/domain-profile-model.cs`; `timewarp-identity` compiles a copy of it (`CompileDomainProfile` in `timewarp-identity.csproj`), so the profile file stays the one source.

- Round 1 M1 requests one sentence in each emitter Design region covering array ownership, copying getters, bytea and field access.

## Session

2026-12-19 — Implementing 638-002 in its claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T03:16:12Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2a91cc4a-7333-4360-a259-0a63494b4317, max-turns 80, artifacts verdict.json — 2026-12-19T03:18:10Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-19T03:23:07Z

## Results

Domain models can now store `byte[]` payloads as PostgreSQL `bytea`. Use `Column(CopyOnGetField: "HandleField")` to store the constructor argument directly and return a copy on every read. Generated EF mappings use the named field. Non-root entities leave mapping to the host. The emitter Design regions, shared profile and aggregate skill document that ownership contract.

### How to validate

Smoke by compiling the generated Badge row and Credential entity with the targeted test below. Expect a plain Bytes property, a field-backed Handle mapped with field access, and a copying PublicMaterial getter without a generated Credential configuration. Applying the facet to a string should report TWE021.

- `./bin/dev build` passed with 0 warnings and 0 errors on the M1 fix.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-row-tests.cs` passed on the M1 fix (project class selection, no standalone JARIBU_MULTI guard).
- `./bin/dev lint-skills` passed all 17 skills and both evaluation specs.
- `ganda repo audit --fix` passed all 47 checks with 0 warnings.

Review disposition: round 2 Done at e63f77e0d. M1 (emitter Design regions) fixed; no open findings.

## Review

- Round 1 M1 addressed in both emitter Design regions. Generated code is unchanged.
- Round 2: Done
