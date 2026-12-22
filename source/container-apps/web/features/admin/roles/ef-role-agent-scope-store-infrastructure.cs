#region Purpose
// EF Core IRoleAgentScopeStore: reads role agent scopes from the Role aggregate's owned rows.
#endregion

#region Design
// Task 473: same split as EfRolePermissionStore. Projects identity.role_agent_scopes through the
// Role mapping instead of loading aggregates; agent-scope approval calls this at token issuance.
// The batch read omits roles with no scopes. Writes go through IRoleStore. Scoped; PostgresDbModule
// registers it in place of InMemoryRoleAgentScopeStore when connected.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles.Infrastructure;

public sealed class EfRoleAgentScopeStore : IRoleAgentScopeStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfRoleAgentScopeStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task<IReadOnlyList<string>> GetScopesForRoleAsync(
    RoleId roleId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();

    return await PostgresDbContext.RolesDbSet
      .AsNoTracking()
      .Where(role => role.Id == roleId)
      .SelectMany(role => role.AgentScopes)
      .Select(agentScopeGrant => agentScopeGrant.Scope)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<IReadOnlyDictionary<RoleId, IReadOnlyList<string>>> GetScopesForRolesAsync(
    IReadOnlyCollection<RoleId> roleIds,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(roleIds);
    cancellationToken.ThrowIfCancellationRequested();

    RoleId[] wanted = [.. roleIds.Distinct()];
    if (wanted.Length == 0)
    {
      return new Dictionary<RoleId, IReadOnlyList<string>>();
    }

    var rows = await PostgresDbContext.RolesDbSet
      .AsNoTracking()
      .Where(role => wanted.Contains(role.Id))
      .SelectMany(role => role.AgentScopes, (role, agentScopeGrant) => new { role.Id, agentScopeGrant.Scope })
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

    return rows
      .GroupBy(row => row.Id)
      .ToDictionary(
        grouping => grouping.Key,
        grouping => (IReadOnlyList<string>)[.. grouping.Select(row => row.Scope)]);
  }
}
