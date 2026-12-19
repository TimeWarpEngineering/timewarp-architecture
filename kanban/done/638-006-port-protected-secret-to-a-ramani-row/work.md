## Goal (implementer restatement)

Model `ProtectedSecret` (`platform/postgres/protected-secret-infrastructure.cs`) as a «Row» and generate its structure and EF configuration. It is the simplest row (string key `Name`, three max lengths), so it is the first proof of 638-001. The secret store stays the only writer.
The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.
Propagation: required

### Requirements
- Add the model holder beside the row, in its namespace, with `.Records(RecordEmission.Off)` and `.ApplyProfile<DomainModel.DomainProfile>()`. «Row» with key `Name`; lengths 128, 256 and 8 as today.
- The hand-written partial keeps `Create`, `Replace` and the private checks. The generated configuration replaces `protected-secret-entity-type-configuration-infrastructure.cs` and keeps `TableName` and `SchemaName`.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).


## Session

Implementing 638-006 in its claimed worktree.

Compared the original row and configuration with both generated files and the retained partial. The row moved from web-infrastructure to web-domain so the partial compiles with its generated structure. Both types keep their namespace. The private parameterless constructor becomes a private constructor taking the six stored attributes by name, as defined by 638-001. The six public auto-properties retain their types, private setters and backing field names. Create, Replace and Require retain their signatures and nonblank checks. The only added public members are NameMaxLength, PurposeMaxLength and SuffixMaxLength. Neither row has a Version or an entity base. Configure, TableName and SchemaName are unchanged in signature or value. The mapping explicitly disables name generation and converts PrincipalId. EF infers requiredness for both non-nullable value types.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-19T05:10:57Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 2d2f9539-f563-408f-80ea-05f8923bc1bb, max-turns 120, artifacts verdict.json — 2026-12-19T05:13:35Z

- Fix pass 2 addressed M1 and M2. Only the skill and this record changed. No test file was edited or requested for rerun.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-19T05:56:16Z

## Results

ProtectedSecretsModel now generates the ProtectedSecret row and its EF configuration for secrets.protected_secrets. The secret store remains the only writer. The partial retains creation, replacement and validation. The PostgreSQL template exclusion also covers the new model test. EF found no schema change. The aggregate skill identifies ProtectedSecret as the first plain Ramani row and points to its holder and partial.

### How to validate

- Smoke with `./bin/dev regenerate-generated`. Expect the two checked-in protected-secrets goldens. Both were generated.
- `./bin/dev build` passed with zero warnings and errors on implementation and fix pass 2.
- Smoke with `./bin/dev test tests/container-apps/web/web-domain-tests/domain-model/protected-secrets-model-definition-tests.cs tests/container-apps/web/web-server-integration-tests/features/agent-chat/chat-target-admin-tests.cs`. Both are project tests without standalone JARIBU_MULTI guards. The CLI ran both in one invocation.
  - `protected-secrets-model-definition-tests.cs` passed. Expect a single ProtectedSecret class and no profile diagnostics.
  - `chat-target-admin-tests.cs` passed. Expect replacement to persist the new suffix and decryptable ciphertext without storing the plaintext.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` reported no changes since the last migration.
- Smoke with `./bin/dev template-smoke --matrix`. All eight variants passed, including generated Jaribu tests where applicable. Expect the holder, partial and definition test in SmokeDefault and none of the three in SmokeNoPostgres. Confirmed both file sets directly.
- `./bin/dev lint-skills` passed all 17 skills and both evaluation specs.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
- Review disposition: approved at round 2 by reviewer-claude (claude-opus-5-5), 0 open findings.
