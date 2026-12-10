# Round 2 — general
**Date:** 2026-12-10
**Scope reviewed:** delta since round 1 (`af32a3cc9..HEAD`). Product change is commit `330eb459c`: five comment lines in the Design region of `source/container-apps/web/features/admin/roles/roles-model.cs`. The land commit touches only `task.md`.

## Summary

Round 1 suggestion M1 asked for the two design notes that left with the deleted hand-written files. Both are now in the `roles-model.cs` Design region. The CA1711 sentence matches the deleted `permission-grant-domain.cs` note (named `PermissionGrant`, not `RolePermission`, because CA1711 reserves the Permission suffix). The `identity.principal_roles` sentence matches the deleted `RoleEntityTypeConfiguration` Design (raw `Guid` owned by the principals slice, `SetPrincipalRoles` accepts only `RoleIds.All`, product roles cannot be deleted). The notes sit inside `#region Design`. The fix-pass record covers this comment-only change (`./bin/dev build` 0 warnings, the `RolesModel.Definition()` test, goldens clean). No new defect on the delta.

## Issues

No new issues. M1 stays fixed; see `merged.md`.

## Evidence

The review prompt listed no screenshots under `evidence/`. None were viewed. The fix is comment-only and the card records no UI change.
