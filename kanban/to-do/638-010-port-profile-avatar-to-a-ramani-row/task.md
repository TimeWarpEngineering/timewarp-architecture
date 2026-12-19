# Port ProfileAvatar to a Ramani row

## Parent

638

## Depends on

- 638-001
- 638-002
- 638-003

## Description

Model `ProfileAvatar` (`features/profile/profile-avatar-infrastructure.cs`) as a «Row» keyed by
`ProfileId`, with the one-to-one cascade foreign key to the profile table and `Bytes` as `bytea`.
It stays a row of its own, not part of the Profile aggregate: the avatar store upserts it on its
own, and a profile read does not load the bytes.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- Model holder in the profile slice. Content type and hash lengths keep their numbers; keep one
  source for them (today `ProfileAvatarRules`).
- `Replace` and the text checks stay on the hand-written partial.
- The public constructor becomes the generated private constructor (638-001). The hand-written
  partial adds `Create(ProfileId, string contentType, string hash, byte[] bytes, DateTimeOffset
  updatedAtUtc)`, which keeps the null-bytes check and `RequireText`, and
  `ef-profile-avatar-store-infrastructure.cs` calls it instead of `new(...)`. The row and its
  configuration stay in `TimeWarp.Architecture.Features.Profiles.Infrastructure` (the holder
  namespace).
- Tests: `profile-avatar-tests.cs` covers `Create`'s checks, and
  `profile-postgres-persistence-tests.cs` still writes and reads an avatar.
- The generated configuration replaces the hand-written one: same table, `ProfileEntityTypeConfiguration.SchemaName`,
  key, cascade foreign key (638-003) and `bytea` column (638-002).
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).

## Checklist

- [ ] Model and partial
- [ ] Generated configuration with the cascade foreign key
- [ ] Pending-model check and avatar tests
- [ ] Golden committed; Design region reconciled

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. Depends on 638-001, 638-002 and 638-003.
- Public constructor to a private constructor and a `Create` factory is the member change this
  port names.
