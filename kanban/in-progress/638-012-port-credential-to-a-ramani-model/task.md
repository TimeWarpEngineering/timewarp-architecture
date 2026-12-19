# Port Credential to a Ramani model

## Parent

638

## Depends on

- 638-002
- 638-004
- 638-005

## Description

Model `Credential` (`libraries/timewarp-identity/credentials/credential.cs`) in
`timewarp-identity` and generate its structure. Behavior stays hand-written.

The library types stay non-root «Entity» classes, off `IAggregateRoot`: the principal and
site-settings stores own `Version`, and a root would be bumped again by `AggregateDbContext`.
`Version` comes from `Entity<TId>` as it does today, and the model sets 638-004's store-owned
version switch so the generated constructor passes the stored version to `base(id, version)`. The host's hand-written EF configuration in
the web app keeps mapping the type, so the generated structure must keep every member it binds.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled" and "Model-sourced aggregate"), as task 638 folded it in.

Propagation: required

## Requirements

- `Handle` and `PublicMaterial` are copy-on-get over `HandleField` and `PublicMaterialField`
  (638-002); the host mapping binds those field names.
- `RegisteredWith` keeps its shape (638-005) and the private scalar members the host maps.
  `Fingerprint` and `IsRevoked` are derived. `CredentialType`, `CreatedAt` and `Label` are
  `ReadOnly`. Nickname and account hint keep their max-length constants under the names the host
  configuration reads, or this task renames them everywhere once.
- The package's public members do not change. Compare the public API before and after.
- Proof, from the skill: no member diff on the type or its configuration (private constructor, backing fields and constants EF or callers bind by name) except what this task names; `dotnet ef migrations has-pending-model-changes` clean, or a migration that says why the schema moved; existing tests that cover the type pass. Say which of constructor accessibility, public members, and `Version` handling this port checked, since `has-pending-model-changes` proves only the store model.
- Version: tests round-trip a nonzero `Version` through `Snapshot` and the in-memory principal store (it holds credentials), and an
  update from a stale copy is refused. Use the existing store contract tests where they already
  cover this and name them.
- A test calls the model's `Definition()`. Run `dev regenerate-generated` and commit the golden under `goldens/domain-model/<model>/`.
- Reconcile the type's Design region with the model. Comments stay inside Purpose, Design, and Open Questions (TWA0054).

## Checklist

- [x] Model and hand-written partial in the library
- [x] Copy-on-get fields and `RegisteredWith` members kept
- [x] Public API unchanged; host mapping, pending-model check, existing tests
- [x] Golden committed; Design region reconciled

## Session

- Created: implement walk on 638 (2026-12-19)

## Notes

- Parent 638. Depends on 638-002, 638-004 and 638-005.
