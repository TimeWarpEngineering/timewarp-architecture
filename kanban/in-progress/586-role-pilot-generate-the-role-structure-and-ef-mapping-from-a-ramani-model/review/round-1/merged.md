# Round 1 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/admin/roles/roles-model.cs:27
- Description: Deleting `permission-grant-domain.cs` and `role-entity-type-configuration-infrastructure.cs` removed two design notes, and `roles-model.cs` did not take them. The task 580 generated-output sketch says both move into the model Design region: the CA1711 reason the child is `PermissionGrant` and not `RolePermission`, and the reason `identity.principal_roles` has no foreign key to `identity.roles` (raw `Guid` owned by the principals slice, `SetPrincipalRoles` accepts only `RoleIds.All`, product roles cannot be deleted). The model Design records column lengths and the AddRoles foreign keys, and stops there. Those two facts are no longer in a file an agent reads when changing the mapping. Task 473's card still has them; the live source does not.
- Suggestion: Add both notes to the `roles-model.cs` Design region, using the wording from the deleted configuration Design and from task 473's CA1711 note.
- Source: general
- Disposition notes: Fixed in implement-fix-2. Both notes added to the `roles-model.cs` Design region, worded from the deleted configuration Design and the deleted `permission-grant-domain.cs` CA1711 note.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

The review prompt listed no screenshots under `evidence/`. None were viewed. The card records no UI change.

Checked, not a finding: a byte compare of the four emitted `artifacts/generated` sources against `goldens/domain-model/roles/*.g.cs` (LF, no BOM) matched. Command: a Python `read_bytes` compare of those four pairs, to test a suspected stale golden. The golden is the emit.
