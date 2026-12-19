# Port ProtectedSecret to a Ramani row

## Parent

638

## Depends on

- 638-001

## Description

Model `ProtectedSecret` (`platform/postgres/protected-secret-infrastructure.cs`) as a «Row» and
generate its structure and EF configuration. It is the simplest row (string key `Name`, three max
lengths), so it is the first proof of 638-001. The secret store stays the only writer.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- Add the model holder beside the row, in its namespace, with `.Records(RecordEmission.Off)` and
  `.ApplyProfile<DomainModel.DomainProfile>()`. «Row» with key `Name`; lengths 128, 256 and 8 as
  today.
- The hand-written partial keeps `Create`, `Replace` and the private checks. The generated
  configuration replaces `protected-secret-entity-type-configuration-infrastructure.cs` and keeps
  `TableName` and `SchemaName`.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).

## Checklist

- [ ] Model and hand-written partial
- [ ] Generated configuration replaces the hand-written one
- [ ] Pending-model check and existing tests
- [ ] Golden committed; Design region reconciled

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. Depends on 638-001.
