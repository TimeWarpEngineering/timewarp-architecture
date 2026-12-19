# Emit binary and copy-on-get byte array attributes

## Parent

638

## Description

Three remaining types hold `byte[]`: `ProfileAvatar.Bytes` and `FeedbackAttachmentBytes.Content`
are plain payload columns stored as `bytea`, and `Credential.Handle` and `Credential.PublicMaterial`
are copy-on-get: a private readonly backing field, and a getter that returns a copy, mapped by EF
through the field. The profile has no tag for either, so the skill lists copy-on-get `byte[]` as
not expressible.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- A `byte[]` attribute is emitted as a `byte[]` property and, on a «Row» or an aggregate root,
  mapped with `HasColumnType("bytea")`.
- A copy-on-get facet (a «Column» tag or a property stereotype; name it in the profile Design
  region) emits a private readonly `byte[]` backing field named by the model (Credential uses
  `HandleField` and `PublicMaterialField`), a getter that returns a copy, and constructor
  assignment of the field. Where the generator writes the EF configuration it maps the property
  with `HasField(<field>)` and `PropertyAccessMode.Field`. A non-root «Entity» gets no
  configuration, so the field name is what the host mapping binds.
- Tests assert the generated property, field and constructor for both facets, and the generated
  mapping text where a configuration is generated.
- Move copy-on-get `byte[]` out of *Not expressible* in `skills/tw-aggregate-pattern`. Run
  `dev lint-skills`.
- Generators live in `source/analyzers/timewarp-architecture-analyzers/generators/`. The profile is `source/container-apps/web/platform/domain-model/domain-profile-model.cs`; `timewarp-identity` compiles a copy of it (`CompileDomainProfile` in `timewarp-identity.csproj`), so the profile file stays the one source.

## Checklist

- [ ] Binary attribute emitted and mapped as `bytea`
- [ ] Copy-on-get facet: field, copying getter, constructor, field-access mapping
- [ ] Analyzer tests
- [ ] Skill updated; `dev lint-skills`

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. No `## Depends on`. 638-009, 638-010 and 638-012 wait on this id.
- A «Row» configuration needs 638-001; this task's mapping tests may use an aggregate root until
  that lands, or depend on it if the implementer prefers one test shape.
