#region Purpose
// Thread-safe in-memory IRoleStore for zero-infra / skip-mode (default without Postgres).
#endregion

#region Design
// Task 473: ConcurrentDictionary keyed by RoleId, process-lifetime singleton like
// InMemoryProfileStore. The constructor seeds the four product roles from ProductRoleSeed with
// RolePermissionSeed.DefaultGrants permissions and no agent scopes, the same starting state the
// PostgreSQL model seeds through HasData.
// Snapshot semantics: Add and Update store a copy, and every read returns a copy, so a handler's
// mutation is invisible to other readers until UpdateAsync, as with the EF store's AsNoTracking
// reads. The copy is rebuilt through Role's public API (Create with the fixed id, then the two
// full-replace setters), so a snapshot can never hold state the aggregate would refuse. Version is
// not tracked here. IRoleStore.ExecuteRoleWriteAsync serializes edits through the same
// MemoryMergeBoundary semaphore as role assignments.
// The authorization read ports in skip-mode (InMemoryRolePermissionStore,
// InMemoryRoleAgentScopeStore) read this store, so a SetRolePermissions write is what the
// permission evaluator sees next.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles.Application;

public sealed class InMemoryRoleStore : IRoleStore
{
  private readonly ConcurrentDictionary<RoleId, Role> Roles = new();

  private readonly MemoryMergeBoundary WriteMemoryMergeBoundary;

  public InMemoryRoleStore(MemoryMergeBoundary? memoryMergeBoundary = null)
  {
    WriteMemoryMergeBoundary = memoryMergeBoundary ?? MemoryMergeBoundary.StandaloneMemoryMergeBoundary;
    foreach (ProductRoleSeed.Entry seedEntry in ProductRoleSeed.Roles)
    {
      var role = Role.Create(seedEntry.RoleId, seedEntry.Name, seedEntry.Description);
      if (RolePermissionSeed.DefaultGrants.TryGetValue(seedEntry.RoleId, out IReadOnlyList<string>? permissionIds))
      {
        role.SetPermissions(permissionIds);
      }

      Roles[role.Id] = role;
    }
  }

  public async Task<TResult> ExecuteRoleWriteAsync<TResult>(Func<Task<TResult>> write, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(write);
    TResult result = default!;
    await WriteMemoryMergeBoundary.WriteAsync(null,
      async () => result = await write().ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
    return result;
  }

  public Task<Role?> FindAsync(RoleId roleId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult(Roles.TryGetValue(roleId, out Role? role) ? Copy(role) : null);
  }

  public Task<IReadOnlyList<Role>> FindManyAsync(
    IReadOnlyCollection<RoleId> ids,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(ids);
    cancellationToken.ThrowIfCancellationRequested();
    List<Role> found = [];
    foreach (RoleId roleId in ids.Distinct())
    {
      if (Roles.TryGetValue(roleId, out Role? role))
      {
        found.Add(Copy(role));
      }
    }

    return Task.FromResult<IReadOnlyList<Role>>(found);
  }

  public Task<IReadOnlyList<Role>> ListAsync(CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    IReadOnlyList<Role> all = [.. Roles.Values.Select(Copy)];
    return Task.FromResult(all);
  }

  public Task AddAsync(Role role, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(role);
    cancellationToken.ThrowIfCancellationRequested();

    if (!Roles.TryAdd(role.Id, Copy(role)))
    {
      throw new InvalidOperationException($"Role '{role.Id}' already exists.");
    }

    return Task.CompletedTask;
  }

  public Task UpdateAsync(Role role, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(role);
    cancellationToken.ThrowIfCancellationRequested();

    Role snapshotRole = Copy(role);
    if (!Roles.TryGetValue(role.Id, out Role? currentRole) || !Roles.TryUpdate(role.Id, snapshotRole, currentRole))
    {
      throw new InvalidOperationException($"Role '{role.Id}' does not exist.");
    }

    return Task.CompletedTask;
  }

  public Task RemoveAsync(RoleId roleId, CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();

    if (!Roles.TryGetValue(roleId, out Role? currentRole))
    {
      throw new InvalidOperationException($"Role '{roleId}' does not exist.");
    }

    currentRole.EnsureRemovable();
    Roles.TryRemove(roleId, out _);
    return Task.CompletedTask;
  }

  private static Role Copy(Role role)
  {
    var copyRole = Role.Create(role.Id, role.Name, role.Description);
    copyRole.SetPermissions(role.Permissions.Select(permissionGrant => permissionGrant.PermissionId));
    copyRole.SetAgentScopes(role.AgentScopes.Select(agentScopeGrant => agentScopeGrant.Scope));
    return copyRole;
  }
}
