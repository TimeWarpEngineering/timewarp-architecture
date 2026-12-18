## Session

- Implementation: 68479 (2026-12-18)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T11:06:26Z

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

## Results

The domain profile now supports an opt-in `ReadOnly` facet. AgentHumanLink assigns AgentPrincipalId, HumanPrincipalId and CreatedAt in its constructor and exposes them as get-only properties. The generator explicitly maps them so EF can bind the constructor. Unmarked properties retain their private setters. No migration is needed.

### How to validate

- Smoke with `./bin/dev regenerate-generated`. Passed. Only the AgentHumanLink domain and EF configuration goldens changed.
- `./bin/dev build` passed with zero warnings and zero errors.
- Smoke with `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs tests/container-apps/web/web-infrastructure-tests/agent-human-link-open-index-tests.cs`. Both files are project tests without a JARIBU_MULTI guard. The CLI selected their classes in one run.
- `domain-model-source-generator-tests.cs` passed all three groups. Expect a constructor assignment, a get-only marked property, a private setter on the unmarked property and explicit EF mapping.
- `agent-human-link-open-index-tests.cs` passed both model and live groups. Expect both principal IDs and the creation time to survive a fresh PostgreSQL context at microsecond precision.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` reported no changes since the last migration.
- `ganda repo audit --fix` passed 47 checks with zero failures or warnings.
