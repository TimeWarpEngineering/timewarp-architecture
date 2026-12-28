#region Purpose
// SetRolePermissions: snapshot refresh for the generated save action.
#endregion

#region Design
// The page owns the permission working copy and passes PermissionIds on the command.
// The action is generated from [ContractState] and is not a draft request, so the handler
// copies those ids. Success updates the snapshot with the echoed ids.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles;

using static SetRolePermissions;

partial class RoleState
{
  partial void OnSetRolePermissionsSucceeded(Response response)
  {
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
