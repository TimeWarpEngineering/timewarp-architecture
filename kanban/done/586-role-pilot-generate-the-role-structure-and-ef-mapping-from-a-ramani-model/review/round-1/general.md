# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch `task/586-role-pilot-generate-the-role-structure-and-ef` vs merge-base `f7f99fe9` (Role model, generated partials and EF mapping, golden writer, Decision 5 text, recorded proof).

## Summary

Role's structure and EF mapping now come from `roles-model.cs`, and the hand-written `role-domain.cs` still holds both factories, the four operations, `AgentScopes` ordering, `IsProductRole`, `EnsureDetails`, `EnsureRemovable`, and `Invariants`. The checked-in golden matches the sources the last build emitted, and the recorded proof covers the member comparison, the EF pending-model check, the unedited Role tests, the matrix variants, and the fast-group golden diff. The gap is design text the task 580 sketch said must move into the model when the hand-written files were deleted.

## Issues

### Issue 1 — Severity: suggestion
- File: source/container-apps/web/features/admin/roles/roles-model.cs:27
- Description: Deleting `permission-grant-domain.cs` and `role-entity-type-configuration-infrastructure.cs` removed two design notes, and `roles-model.cs` did not take them. The task 580 generated-output sketch says both move into the model Design region: the CA1711 reason the child is `PermissionGrant` and not `RolePermission`, and the reason `identity.principal_roles` has no foreign key to `identity.roles` (raw `Guid` owned by the principals slice, `SetPrincipalRoles` accepts only `RoleIds.All`, product roles cannot be deleted). The model Design records column lengths and the AddRoles foreign keys, and stops there. Those two facts are no longer in a file an agent reads when changing the mapping. Task 473's card still has them; the live source does not.
- Suggestion: Add both notes to the `roles-model.cs` Design region, using the wording from the deleted configuration Design and from task 473's CA1711 note.
- Status: open

## Evidence

The review prompt listed no screenshots under `evidence/`. None were viewed. The card records no UI change.
