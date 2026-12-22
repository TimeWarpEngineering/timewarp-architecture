#region Purpose
// Skip-mode IRoleAgentScopeStore: reads a role's agent scopes from the in-memory Role aggregate store.
#endregion

#region Design
// Task 473: same split as InMemoryRolePermissionStore. Agent-scope approval reads this platform
// port; the Roles slice owns the data and writes through IRoleStore (SetRoleAgentScopes). Product
// roles start with no agent scopes, so a new agent whose effective role is Member may request
// only identity:read. Roles with no scopes are omitted from the batch read. Singleton over the
// singleton InMemoryRoleStore; PostgresDbModule replaces it with EfRoleAgentScopeStore.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles.Application;

public sealed class InMemoryRoleAgentScopeStore : IRoleAgentScopeStore
{
  private readonly InMemoryRoleStore InMemoryRoleStore;

  public InMemoryRoleAgentScopeStore(InMemoryRoleStore inMemoryRoleStore)
  {
    InMemoryRoleStore = inMemoryRoleStore ?? throw new ArgumentNullException(nameof(inMemoryRoleStore));
  }

  public async Task<IReadOnlyList<string>> GetScopesForRoleAsync(
    RoleId roleId,
    CancellationToken cancellationToken = default)
  {
    Role? role = await InMemoryRoleStore.FindAsync(roleId, cancellationToken).ConfigureAwait(false);
    return role is null ? [] : [.. role.AgentScopes.Select(agentScopeGrant => agentScopeGrant.Scope)];
  }

  public async Task<IReadOnlyDictionary<RoleId, IReadOnlyList<string>>> GetScopesForRolesAsync(
    IReadOnlyCollection<RoleId> roleIds,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(roleIds);
    IReadOnlyList<Role> roles = await InMemoryRoleStore
      .FindManyAsync([.. roleIds.Distinct()], cancellationToken)
      .ConfigureAwait(false);

    return roles
      .Where(role => role.AgentScopes.Count > 0)
      .ToDictionary(
        role => role.Id,
        role => (IReadOnlyList<string>)[.. role.AgentScopes.Select(agentScopeGrant => agentScopeGrant.Scope)]);
  }
}
