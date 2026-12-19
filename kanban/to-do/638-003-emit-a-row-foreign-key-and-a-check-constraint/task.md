# Emit a row foreign key and a check constraint

## Parent

638

## Depends on

- 638-001

## Description

Two rows carry relational constraints the profile cannot state. `ProfileAvatar`'s key is also a
required one-to-one foreign key to the profile table with cascade delete (deleting a profile
removes its avatar). `CreditBalance` has the check constraint
`CK_credit_balances_Balance_not_negative` (`"Balance" >= 0`). The skill lists check constraints
as not expressible.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- A «Row» can name a required one-to-one foreign key from its key to another modelled class's
  table, with a delete behavior. The consumer shape is
  `profile-avatar-entity-type-configuration-infrastructure.cs`: `HasOne<Profile>().WithOne()`,
  `HasForeignKey<ProfileAvatar>(ProfileId)`, `OnDelete(DeleteBehavior.Cascade)`. No navigation
  property is generated on either side.
- A class can name a check constraint (name and SQL) that the configuration emits with
  `ToTable(..., table => table.HasCheckConstraint(name, sql))`. The consumer is `CreditBalance`.
- Tests assert the generated configuration text for both. Move check constraints out of
  *Not expressible* in `skills/tw-aggregate-pattern`. Run `dev lint-skills`.
- Generators live in `source/analyzers/timewarp-architecture-analyzers/generators/`. The profile is `source/container-apps/web/platform/domain-model/domain-profile-model.cs`; `timewarp-identity` compiles a copy of it (`CompileDomainProfile` in `timewarp-identity.csproj`), so the profile file stays the one source.

## Checklist

- [ ] Foreign key facet on «Row»
- [ ] Check constraint facet
- [ ] Analyzer tests
- [ ] Skill updated; `dev lint-skills`

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. Depends on 638-001 («Row»). 638-008 and 638-010 wait on this id.
