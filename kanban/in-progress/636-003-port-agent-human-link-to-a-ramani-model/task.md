# Port AgentHumanLink to a Ramani model

## Parent

636

## Description

Move AgentHumanLink's structure onto a Ramani class model once the generators emit its index,
its column defaults, and its jsonb string list. Behavior stays hand-written. The schema stays
the same, or the migration says why it moved.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled"), folded in on 636.

Propagation: required

## Depends on

- 636-002

## Requirements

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

## Checklist

- [x] Class model plus hand-written behavior partial
- [x] Generated mapping keeps the filtered unique index, both defaults, and the jsonb converter
- [x] Pending-model check, `Version` still a concurrency token, existing tests
- [x] Golden committed

## Session

- Created: 2777564 (2026-12-18)

## Notes

- Parent 636. Blocked until 636-002 has merged to the default branch.
- Out of scope: the identity library. Scope grants stay the plain row `PrincipalAgentScopeGrant`.
- Park resolved (2026-12-18, launcher session 8617ceed): the 636-007 card now carries the spec this
  walk proposed in `work.md` (review round 2 M2), published to master (`ee90bcfda`). M2 needs no
  further change on this branch; mark it fixed and continue.
