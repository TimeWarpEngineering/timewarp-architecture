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

### Fix pass M1

- Name the missing read-only facet, private setters and assignment rule in the Design region.
- File a follow-up under 636 for a read-only attribute facet that makes the domain emitter write `{ get; }`.

### Fix pass M2

- Write the 636-007 card with Parent 636, the description, requirements and checklist from M1.
- Include the AgentHumanLink Design update when the properties become get-only, then land the card.

## Session

636-002 merged in #847. Port the link in the claimed worktree.

The generated scalar properties have private setters, including the principal ids and CreatedAt. The public surface stays read-only and the behavior partial never reassigns those three values. The identity library and PrincipalAgentScopeGrant are unchanged.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T07:05:23Z
- Review oracle round 1: claude (vendor anthropic, model claude-opus-5-5), effort 2, roster general, turn cap 120. Session id not reported. 1 open suggestion (M1), fix pass requested — 2026-12-18
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 45756775-c46d-4368-9cfe-259419f20b4e, max-turns 120, artifacts general.md, merged.md — 2026-12-18T07:07:54Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-18T07:14:43Z
- Review oracle round 2: claude (vendor anthropic, model claude-opus-5-5), effort 1, roster general, turn cap 80. Session id not reported. M1 fixed, 1 new open suggestion (M2), fix pass requested — 2026-12-18
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Blocked — 2026-12-18T07:22:03Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-18T07:31:07Z
- Review oracle round 3: claude (vendor anthropic, model claude-opus-5-5), effort 1, roster general, turn cap 80. Session id not reported. M2 fixed, new nit M3 wontfix, disposition accepted-exceptions — 2026-12-18
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2881b-a8a8-79a1-9889-61adf24ba769, max-turns 500, Done — 2026-12-18T07:48:30Z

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

### M1 fix pass

The Design region explains why AgentPrincipalId, HumanPrincipalId and CreatedAt have private setters and how the partial keeps them fixed. Smoke by comparing the partial to the generated golden. Expect all three values to enter through the constructor with no subsequent assignment in the partial.

- `./bin/dev build` passed with zero warnings and zero errors.
- No test files changed or were named by M1. Only the Design comment changed in source.
- `ganda repo audit --fix` passed 46 checks with zero failures and one informational warning about the live 636-005 walk.

Follow-up 636-007 was created under 636. Add a read-only attribute facet to the domain profile and emit `{ get; }` for marked properties. Mark these three properties, verify constructor assignment and EF materialization, and regenerate the golden. Unmarked properties should retain private setters.

### M2 fix pass

No product change: M2 concerns the spec for follow-up 636-007. Its creation commit 497242da2 and board commit 97be37daf contain the template. The card is absent from this branch and has a separate live claim (session 893309). This walk is confined to the 636-003 claim.

Smoke with `ganda kanban show 636-007` after the owning claim publishes the spec. Expect Parent 636 and the following scope in place of the template.

- `./bin/dev build` passed with zero warnings and zero errors.
- No tests selected. M2 names no test file and this pass edits only the work log.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

#### Proposed 636-007 card

```markdown
# Add a read-only attribute facet to emit get-only domain properties for AgentHumanLink

## Parent

636

## Description

AgentHumanLink assigns AgentPrincipalId, HumanPrincipalId and CreatedAt only at construction. The domain generator emits private setters for all three, so the partial can still reassign them. Express the constraint in the Ramani model and enforce it at compile time.

## Depends on

- 636-003

## Requirements

- Add an opt-in read-only attribute facet to the domain profile. Emit `{ get; }` for marked attributes and preserve private setters for unmarked attributes.
- Mark AgentPrincipalId, HumanPrincipalId and CreatedAt in AgentHumanLinksModel. Preserve constructor assignment, EF materialization and the existing schema.
- Update the AgentHumanLink Design region when the properties become get-only. Replace the missing-facet explanation with the constructor assignment rule.

## Checklist

- [ ] Test generation for marked and unmarked attributes.
- [ ] Mark the three creation values and update the Design region.
- [ ] Verify all three values after construction and after saving and reloading through a fresh EF context.
- [ ] Check for pending EF model changes and expect none.
- [ ] Run `./bin/dev regenerate-generated` and commit the updated golden.

## Session

- Created: 893309 (2026-12-18)
```

### M2 verification after resume

No product change: M2 is fixed per the resume note in task.md. The launcher published the 636-007 spec from ee90bcfda to master in 87dea7f22. The child ID identifies parent 636 under the kanban naming convention. The published card omits the separate Parent heading shown in the proposal.

Smoke with `git show 87dea7f22 -- 'kanban/to-do/636-007*'`. Expect a dependency on 636-003, opt-in get-only generation for the three creation values, private setters elsewhere, the Design rewrite, construction and EF reload checks, a schema check and golden regeneration. Verified all items and confirmed the card matches ee90bcfda with `git diff --exit-code ee90bcfda 87dea7f22 -- 'kanban/to-do/636-007*'`.

- `./bin/dev build` passed with zero errors and zero warnings.
- No test files changed or named by M2. This pass only records the verification.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review

- Round 1 (effort 2, roster general): 0 bug, 1 suggestion, 0 nit. All open: M1. A fix pass is requested. Disposition is pending.
- Round 2 (effort 1, roster general, delta 043b8224a..64a6d9d7b): M1 fixed. New M2 (suggestion,
  open): the follow-up card 636-007 is still the empty create template and has no Parent 636.
  Counts: 0 bug, 1 suggestion open, 1 suggestion fixed, 0 nit. A fix pass is requested.
  Disposition is pending.
- Round 3 (effort 1, roster general, delta 64a6d9d7b..88a8dffcb): M2 fixed. The 636-007 spec is on
  master (87dea7f22). New M3 (nit): the card has no `## Parent` 636 heading. M3 is wontfix on this
  id because the card is held by its own claim and is not on this branch.
- Final counts: bug 0; suggestion 2 fixed; nit 1 wontfix; 0 open.
- Disposition: **accepted-exceptions** (M3 wontfix, rationale in `review/disposition.md`).
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`,
  `review/round-2/general.md`, `review/round-2/merged.md`, `review/round-3/general.md`,
  `review/round-3/merged.md`, `review/disposition.md`.

## Review

- Round 1: Blocked — open M1
- Round 2: Blocked — open M2
- Round 3: Done
## Blocked

2026-12-18: Publish the prepared specification through the existing 636-007 claim, session 893309. This walk is restricted to the 636-003 worktree.

Resolved 2026-12-18: the launcher published the spec to master (87dea7f22). Review round 3 confirmed it.
