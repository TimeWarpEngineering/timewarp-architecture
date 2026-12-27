#region Purpose
// SetRoleAgentScopes: snapshot refresh for the generated save action.
#endregion

#region Design
// Same shape as SetRolePermissions. The page owns the agent-scope working copy and passes
// Scopes on the command. Success does not fetch. The open role's scope list becomes the
// echoed scopes.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles;

using static SetRoleAgentScopes;

partial class RoleState
{
  partial void OnSetRoleAgentScopesSucceeded(Response response)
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
      permissions: [.. snapshotResponse.Permissions],
      agentScopes: [.. response.Scopes]
    );
  }
}
