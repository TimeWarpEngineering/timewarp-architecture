## Session

- Implementation: 68479 (2026-12-18)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T11:06:26Z
- Review oracle round 1: claude (claude-opus-5-5), session not reported, effort 1, roster general, turn cap 80 — 2026-12-18
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a1bc9a1b-7e86-498e-9df8-412ce21935fc, max-turns 80, artifacts general.md, merged.md — 2026-12-18T11:08:32Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-18T11:19:43Z
- Review oracle round 2: claude (claude-opus-5-5), session not reported, effort 1, roster general, turn cap 80, artifacts round-2/general.md, round-2/merged.md, disposition.md — 2026-12-18

## Goal (implementer restatement)

AgentHumanLink assigns AgentPrincipalId, HumanPrincipalId and CreatedAt only at construction. The domain generator emits private setters for all three, so the partial can still reassign them. Express the constraint in the Ramani model and enforce it at compile time.
- 636-003
- Add an opt-in read-only attribute facet to the domain profile. Emit `{ get; }` for marked attributes and preserve private setters for unmarked attributes.
- Mark AgentPrincipalId, HumanPrincipalId and CreatedAt in AgentHumanLinksModel. Preserve constructor assignment, EF materialization and the existing schema.
- Update the AgentHumanLink Design region when the properties become get-only. Replace the missing-facet explanation with the constructor assignment rule.
- Test generation for marked and unmarked attributes.
- Mark the three creation values and update the Design region.
- Verify all three values after construction and after saving and reloading through a fresh EF context.
- Check for pending EF model changes and expect none.
- Run `./bin/dev regenerate-generated` and commit the updated golden.

- Round 1 M1 requests refusal tests and reader errors for ReadOnly on omitted, derived and value-object attributes.

## Results

The domain profile now supports an opt-in `ReadOnly` facet. AgentHumanLink assigns AgentPrincipalId, HumanPrincipalId and CreatedAt in its constructor and exposes them as get-only properties. The generator explicitly maps them so EF can bind the constructor. Unmarked properties retain their private setters. The reader reports TWE021 when ReadOnly is applied to a derived attribute, a value-object attribute or a property omitted from the constructor. No migration is needed.

### How to validate

- Smoke with `./bin/dev regenerate-generated`. Passed. Only the AgentHumanLink domain and EF configuration goldens changed.
- `./bin/dev build` passed with zero warnings and zero errors.
- Smoke with `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs tests/container-apps/web/web-infrastructure-tests/agent-human-link-open-index-tests.cs`. Both files are project tests without a JARIBU_MULTI guard. The CLI selected their classes in one run.
- `domain-model-source-generator-tests.cs` passed all three groups. Expect a constructor assignment, a get-only marked property, a private setter on the unmarked property and explicit EF mapping.
- `agent-human-link-open-index-tests.cs` passed both model and live groups. Expect both principal IDs and the creation time to survive a fresh PostgreSQL context at microsecond precision.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` reported no changes since the last migration.
- `ganda repo audit --fix` passed 47 checks with zero failures or warnings.

### Round 1 fix validation

- `./bin/dev build` passed with zero errors and warnings after extracting shared probe setup to resolve TWA0038.
- Smoke with `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs`. All three project test groups passed. Expect TWE021 and no generated sources for each of the three invalid combinations.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review

- Round 1 (effort 1, roster: general), range d705d9817..cd4a6f04f. Counts: bug 0, suggestion 1 open (M1), nit 0. Disposition pending: M1 needs a fix pass. The reader should refuse `«ReadOnly»` combined with `OmitFromConstructor`, a derived attribute, or a value-object attribute.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- The goal restatement matches `task.md`; no misread.
- Round 2 (effort 1, roster: general), range cd4a6f04f..f394c272a (the fix delta). M1 fixed by 40cd20b6b. New M2 (nit): the `tw-aggregate-pattern` Stereotypes bullet does not list `«ReadOnly»`. It is outside the delta and the facet is documented in the `domain-profile-model.cs` Design region, so it was marked wontfix.
- Final counts: bug 0; suggestion 1 fixed (M1); nit 1 wontfix (M2); 0 open.
- Disposition: **accepted-exceptions** (M2 wontfix; rationale in `review/disposition.md`).
- Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Review

- Round 1: Blocked — open M1
- M1 addressed in the fix pass with reader validation and three refusal tests.
- Round 2: Done
