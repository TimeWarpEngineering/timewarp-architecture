# Port the principal role and scope rows to Ramani rows

## Parent

638

## Depends on

- 638-001

## Description

Model `PrincipalRoleAssignment` (`features/admin/principals/`) and `PrincipalAgentScopeGrant`
(`platform/authorization/`) as «Row»s with composite keys `(PrincipalId, RoleId)` and
`(PrincipalId, Scope)`. They stay host-owned joins: not part of the packaged Principal, no
foreign key, written by their replace-set stores.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- One model holder per row, each in its row's folder and namespace (the namespaces avoid TWA0009
  today; keep them).
- The rows have public setters today and the stores build them with object initializers. The
  generated shape uses the constructor; update the store call sites. Same tables, keys, and
  `Scope` max length 64.
- The generated configurations replace the two hand-written ones and keep `TableName` and
  `SchemaName`.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).

## Checklist

- [ ] Two models and their partials
- [ ] Store call sites use the generated constructor
- [ ] Pending-model check and existing tests
- [ ] Goldens committed; Design regions reconciled

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. Depends on 638-001.
- Public setters to constructor is the one member change this port names.
