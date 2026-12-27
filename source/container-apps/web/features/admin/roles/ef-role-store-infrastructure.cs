#region Purpose
// EF Core IRoleStore: durable Role persistence (identity.roles and its owned grant rows) behind the postgres flag.
#endregion

#region Design
// Task 473, like EfProfileStore. Semantics match InMemoryRoleStore:
//   - Find / FindMany / List: AsNoTracking rows with both owned collections, or null / absent
//   - Add: insert; duplicate id (pre-check or 23505) → InvalidOperationException
//   - Update: load the tracked row, replay the named mutations (UpdateDetails, SetPermissions,
//     SetAgentScopes) from the caller's instance, SaveChanges. The full-replace setters keep rows
//     already present, so EF deletes and inserts only the difference; AggregateDbContext runs
//     Invariants and bumps Version (child-only changes resolve to the root).
//   - Remove: load tracked, Role.EnsureRemovable (product roles throw), remove; owned rows go
//     with the root.
// Every read uses AsSplitQuery: two owned collections in one query would multiply rows and log
// EF's multiple-collection warning. Scoped lifetime (depends on scoped PostgresDbContext);
// PostgresDbModule registers it in place of the singleton InMemoryRoleStore when connected.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles.Infrastructure;

public sealed class EfRoleStore : IRoleStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfRoleStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task<TResult> ExecuteRoleWriteAsync<TResult>(Func<Task<TResult>> write, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(write);
    TResult result = default!;
    await PostgresSave.ExecuteAsync(PostgresDbContext, async () =>
    {
      PostgresDbContext.ChangeTracker.Clear();
      await PrincipalWriteGuard.LockRoleWritesAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
      result = await write().ConfigureAwait(false);
    }, cancellationToken).ConfigureAwait(false);
    return result;
  }

  public async Task<Role?> FindAsync(RoleId roleId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.RolesDbSet.AsNoTracking().AsSplitQuery()
      .FirstOrDefaultAsync(role => role.Id == roleId, cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<IReadOnlyList<Role>> FindManyAsync(
    IReadOnlyCollection<RoleId> ids,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(ids);
    cancellationToken.ThrowIfCancellationRequested();
    RoleId[] wanted = [.. ids.Distinct()];
    if (wanted.Length == 0)
    {
      return [];
    }

    return await PostgresDbContext.RolesDbSet.AsNoTracking().AsSplitQuery()
      .Where(role => wanted.Contains(role.Id))
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task<IReadOnlyList<Role>> ListAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return await PostgresDbContext.RolesDbSet.AsNoTracking().AsSplitQuery()
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
  }

  public async Task AddAsync(Role role, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(role);
    cancellationToken.ThrowIfCancellationRequested();

    bool exists = await PostgresDbContext.RolesDbSet.AsNoTracking()
      .AnyAsync(rowRole => rowRole.Id == role.Id, cancellationToken)
      .ConfigureAwait(false);
    if (exists)
    {
      throw new InvalidOperationException($"Role '{role.Id}' already exists.");
    }

    PostgresDbContext.RolesDbSet.Add(role);
    try
    {
      await PostgresSave.SaveAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateException dbUpdateException) when (IsUniqueViolation(dbUpdateException))
    {
      PostgresDbContext.Entry(role).State = EntityState.Detached;
      throw new InvalidOperationException($"Role '{role.Id}' already exists.", dbUpdateException);
    }
  }

  public async Task UpdateAsync(Role role, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(role);
    cancellationToken.ThrowIfCancellationRequested();

    Role storedRole = await LoadTrackedAsync(role.Id, cancellationToken).ConfigureAwait(false);
    storedRole.UpdateDetails(role.Name, role.Description);
    storedRole.SetPermissions(role.Permissions.Select(permissionGrant => permissionGrant.PermissionId));
    storedRole.SetAgentScopes(role.AgentScopes.Select(agentScopeGrant => agentScopeGrant.Scope));

    await PostgresSave.SaveAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
  }

  public async Task RemoveAsync(RoleId roleId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();

    Role storedRole = await LoadTrackedAsync(roleId, cancellationToken).ConfigureAwait(false);
    storedRole.EnsureRemovable();
    PostgresDbContext.RolesDbSet.Remove(storedRole);

    await PostgresSave.SaveAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
  }

  private async Task<Role> LoadTrackedAsync(RoleId roleId, CancellationToken cancellationToken)
  {
    Role? storedRole = await PostgresDbContext.RolesDbSet.AsSplitQuery()
      .FirstOrDefaultAsync(role => role.Id == roleId, cancellationToken)
      .ConfigureAwait(false);
    return storedRole ?? throw new InvalidOperationException($"Role '{roleId}' does not exist.");
  }

  private static bool IsUniqueViolation(DbUpdateException dbUpdateException)
  {
    Exception? currentException = dbUpdateException;
    while (currentException is not null)
    {
      string text = currentException.GetType().FullName + " " + currentException.Message;
      if (text.Contains("23505", StringComparison.Ordinal)
          || text.Contains("unique", StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }

      currentException = currentException.InnerException;
    }

    return false;
  }
}
