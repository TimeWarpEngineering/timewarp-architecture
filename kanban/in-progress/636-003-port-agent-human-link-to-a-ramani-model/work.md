## Goal (implementer restatement)

### Description

Move AgentHumanLink's structure onto a Ramani class model once the generators emit its index,
its column defaults, and its jsonb string list. Behavior stays hand-written. The schema stays
the same, or the migration says why it moved.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled"), folded in on 636.
### Requirements

- Add the class model in `source/container-apps/web/features/agent-links/`, slice namespace,
  same holder shape as Role (`<Plural>Model`, `.Records(RecordEmission.Off)`,
  `.ApplyProfile<DomainModel.DomainProfile>()`). «AggregateRoot». `agent-human-link-domain.cs`
  becomes the hand-written partial: `Create`, Approve, Deny, Revoke, grant mutations, and
  `Invariants`. Do not change those rules.
- The generated configuration reproduces the hand-written mapping in
  `agent-human-link-entity-type-configuration-infrastructure.cs`:
  - unique filtered index on `(AgentPrincipalId, HumanPrincipalId)` using the same filter the
    hand-written configuration uses (`OpenLinkIndexFilter`)
  - `GrantsAllPermissions` default false
  - `GrantedPermissionIds` as jsonb, default `'[]'::jsonb`, with the named converter and comparer
- `Version` stays a concurrency token because this type is `IAggregateRoot`.
- Proof: `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why.
  That command does not prove the filter, the default, or the converter. Say which of those
  this port checked, and keep a test that round-trips the permission-id list. Existing
  agent-link tests pass. `dev regenerate-generated` and commit the golden.
- Reconcile the Design region once the model exists. No task number and no since/until dating
  in a comment (TWA0054).

### Checklist

- Class model plus hand-written behavior partial
- Generated mapping keeps the filtered unique index, both defaults, and the jsonb converter
- Pending-model check, `Version` still a concurrency token, existing tests
- Golden committed

## Session

636-002 merged in #847. Port the link in the claimed worktree.

The generated scalar properties have private setters, including the principal ids and CreatedAt. The public surface stays read-only and the behavior partial never reassigns those three values. The identity library and PrincipalAgentScopeGrant are unchanged.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T07:05:23Z

## Results

AgentHumanLinksModel generates the aggregate structure and EF mapping. The hand-written partial retains creation, transitions, grants and invariants. The configuration partial supplies the existing open-link filter and permission list converter and comparer. Tests cover both defaults, Version concurrency, filtered uniqueness and a JSON permission list saved and reloaded through separate PostgreSQL contexts. EF reported no schema change.

### How to validate

Smoke with the commands below and Docker available. Expect a duplicate open pair to fail, a denied pair to allow a new request and an approved link to retain its permission ids after reloading.

- `./bin/dev build` passed with zero errors and warnings after correcting nullable and identifier diagnostics in the new tests.
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/{profile-model-mapping,agent-human-link-open-index}-tests.cs source/container-apps/web/features/agent-links/{agent-human-link,agent-link-delegation,revoke-agent-human-link/revoke-agent-human-link,list-agent-human-links/list-agent-human-links}-tests.cs` passed all seven groups in one call. The two project files lack the JARIBU_MULTI guard and dev selected their classes.
  - `profile-model-mapping-tests.cs` passed, including Version, both defaults, JSON conversion and comparer equality.
  - `agent-human-link-open-index-tests.cs` passed the model check and three live PostgreSQL cases with zero skips.
  - `agent-human-link-tests.cs` passed.
  - `agent-link-delegation-tests.cs` passed.
  - `revoke-agent-human-link-tests.cs` passed.
  - `list-agent-human-links-tests.cs` passed.
- `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build` reported no changes since the last migration.
- `./bin/dev regenerate-generated` passed and added only the two agent-human-links goldens.
- `./bin/dev check-version` passed for 2.0.0-beta.43.
- `./bin/dev template-smoke` passed for the default generated app.
- `ganda repo audit --fix` passed with 46 checks, zero failures and one informational warning about the separate live 636-005 walk.
