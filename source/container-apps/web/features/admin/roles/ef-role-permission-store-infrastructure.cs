#region Purpose
// EF Core IRolePermissionStore: reads a role's permission ids from the Role aggregate's owned rows.
#endregion

#region Design
// Task 473: the platform read port implemented by the Roles slice (platform never references a
// product slice). Projects identity.role_permissions through the Role mapping (SelectMany over
// the owned collection) instead of loading the aggregate: the permission evaluator calls this on
// the request path. Empty when the role has no rows or does not exist. Writes go through
// IRoleStore. Scoped (depends on scoped PostgresDbContext); PostgresDbModule registers it in
// place of InMemoryRolePermissionStore when connected.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles.Infrastructure;

public sealed class EfRolePermissionStore : IRolePermissionStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfRolePermissionStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task<IReadOnlyList<string>> GetPermissionIdsForRoleAsync(
    Guid roleId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    var idRoleId = RoleId.From(roleId);

    return await PostgresDbContext.RolesDbSet
      .AsNoTracking()
      .Where(role => role.Id == idRoleId)
      .SelectMany(role => role.Permissions)
      .Select(permission => permission.PermissionId)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
  }
}
