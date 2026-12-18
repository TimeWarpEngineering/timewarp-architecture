# Port Profile to a Ramani model

## Parent

636

## Description

Move Profile's structure onto a Ramani class model and generate it the way Role is generated.
Behavior stays hand-written. This is the first port because the current generators can emit a
scalar aggregate. No generator task blocks it.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced
aggregate"), folded in on 636. Role stays the golden. Profile is not a second pattern.

Propagation: required

## Requirements

- Add `profiles-model.cs` in `source/container-apps/web/features/profile/`, slice namespace,
  `sharedLayers`, `.Records(RecordEmission.Off)`, `.ApplyProfile<DomainModel.DomainProfile>()`.
  Stereotypes follow Role: «AggregateRoot» (table and schema `profiles`), one «Id» named `Id`
  of type `ProfileId`, «Column» for the scalar attributes.
- `profile-domain.cs` becomes the hand-written partial: `Create`, named mutations, and the
  nested private `Invariants`. No base list on that partial. Do not change behavior.
- The generated configuration replaces
  `profile-entity-type-configuration-infrastructure.cs` and keeps `public const string SchemaName`.
  `ProfileAvatarEntityTypeConfiguration` reads `ProfileEntityTypeConfiguration.SchemaName`. A
  missing constant breaks that file. Same table, schema, and columns.
- Length constants. The emitter names a constant `<Attribute>MaxLength` when a class has more
  than one max length (`domain-model-emitter.cs`, `MaxLengthConstant`). DisplayName and Email
  become `DisplayNameMaxLength` and `EmailMaxLength`. Update every domain reference in this
  change. Do not leave `MaxDisplayNameLength` or `MaxEmailLength` beside the generated names.
  Contract validators duplicate the numeric literals and must not reference domain. The numbers
  stay 100 and the existing email cap.
- `Version` stays a concurrency token because Profile is `IAggregateRoot`.
  `AggregateDbContext` supplies that. The aggregate mapping does not call
  `.IsConcurrencyToken()`.
- Do not model `ProfileAvatar`. It stays a plain row.
- Proof, from the skill: no member diff on the root or the configuration except the constant
  rename this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration
  that says why the schema moved; existing Profile tests pass. `has-pending-model-changes`
  proves the store model. It does not prove constructor accessibility or that `Version` is a
  concurrency token. Say which of those this port checked. Add a test that calls
  `ProfilesModel.Definition()`. Run `dev regenerate-generated` and commit
  `goldens/domain-model/profiles/`.
- Reconcile the Profile Design regions with the model once it exists. Comments stay inside
  Purpose, Design, and Open Questions, with no task number and no since/until dating (TWA0054).

## Checklist

- [ ] `profiles-model.cs` and hand-written behavior partial
- [ ] Generated configuration keeps `SchemaName`; avatar still compiles
- [ ] Length constants renamed once, contracts keep the same numbers
- [ ] Pending-model check, `Version` still a concurrency token, existing tests
- [ ] Golden committed; Design regions reconciled

## Session

- Created: 2777564 (2026-12-18)

## Notes

- Parent 636. No `## Depends on`. The generators already emit this shape.
- Out of scope: AgentHumanLink, FeedbackItem, FeedbackAttachment, the identity library, and the nine plain rows.
