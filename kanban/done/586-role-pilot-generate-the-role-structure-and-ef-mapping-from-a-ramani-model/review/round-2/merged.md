# Round 2 — merged findings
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
- Description: Deleting `permission-grant-domain.cs` and `role-entity-type-configuration-infrastructure.cs` removed two design notes, and `roles-model.cs` did not take them. The task 580 generated-output sketch says both move into the model Design region: the CA1711 reason the child is `PermissionGrant` and not `RolePermission`, and the reason `identity.principal_roles` has no foreign key to `identity.roles` (raw `Guid` owned by the principals slice, `SetPrincipalRoles` accepts only `RoleIds.All`, product roles cannot be deleted).
- Suggestion: Add both notes to the `roles-model.cs` Design region, using the wording from the deleted configuration Design and from task 473's CA1711 note.
- Source: general
- Disposition notes: Fixed in implement-fix-2 (`330eb459c`). Round 2 re-read the five added lines against the deleted `permission-grant-domain.cs` Design and the deleted `RoleEntityTypeConfiguration` Design. Both facts are in the model Design region, inside `#region Design`, and the wording matches those sources. No new findings on the delta.

## Duplicates / conflicts

- One reviewer. Nothing to collapse. No new IDs.

## Evidence

The review prompt listed no screenshots under `evidence/`. None were viewed. The round 2 delta is five Design-region comment lines, and the card records no UI change.
