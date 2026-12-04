#region Purpose
// SetRolePermissions: success flag and snapshot refresh for the generated save action.
#endregion

#region Design
// The page owns the permission working copy and passes PermissionIds on the command.
// The action is generated from [ContractState] and is not a draft request, so the handler
// copies those ids. OnBuilding clears the success flag before the send. Success stores the
// echoed ids on the open role and sets the flag. A failed write leaves the snapshot and the
// flag alone, so the page keeps its working copy. This file has no toggle action.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles;

using static SetRolePermissions;

partial class RoleState
{
  partial void OnBuildingSetRolePermissionsRequest(Command requestCommand)
  {
    _ = requestCommand;
    LastSetRolePermissionsSucceeded = false;
  }

  partial void OnSetRolePermissionsSucceeded(Response response)
  {
    LastSetRolePermissionsSucceeded = true;
    if (RoleSnapshotResponse is not { } snapshotResponse)
    {
      return;
    }

    RoleSnapshotResponse = new GetRole.Response
    (
      roleId: snapshotResponse.RoleId,
      name: snapshotResponse.Name,
      description: snapshotResponse.Description,
      permissions: [.. response.PermissionIds],
      agentScopes: [.. snapshotResponse.AgentScopes]
    );
  }
}
