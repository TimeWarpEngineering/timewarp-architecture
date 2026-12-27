#region Purpose
// Thread-safe in-memory IPrincipalRoleStore for zero-infra / skip-mode (default without Postgres).
#endregion

#region Design
// Task 147-004: ConcurrentDictionary keyed by PrincipalId; Set replaces the full list (snapshot).
// Missing key and empty list are both "no stored roles" — Get returns empty array so the
// effective-roles resolver can apply the kind-aware default (Member for a human, none for an
// agent or a service). Singleton process lifetime matches
// InMemoryPrincipalStore registration (zero-infra default). PostgresDbModule swaps to scoped
// EfPrincipalRoleStore when a connection string is present (task 147-006).
// First-admin claim: Gate lock serializes TryClaimFirstAdministratorAsync so concurrent passkey
// creates cannot all observe "no Administrator" and all write. Features substrate namespace —
// see IPrincipalRoleStore Design (shared by Identity + Admin without TWA0009).
#endregion

namespace TimeWarp.Architecture.Features;

public sealed class InMemoryPrincipalRoleStore(MemoryMergeBoundary? memoryMergeBoundary = null) : IPrincipalRoleStore
{
  private static readonly MemoryMergeBoundary StandaloneMemoryMergeBoundary = new();
  private readonly MemoryMergeBoundary WriteMemoryMergeBoundary = memoryMergeBoundary ?? StandaloneMemoryMergeBoundary;
  private readonly ConcurrentDictionary<PrincipalId, RoleId[]> Assignments = new();
  private readonly Lock FirstAdminGateLock = new();

  public Task<IReadOnlyList<RoleId>> GetRoleIdsAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();
    if (!Assignments.TryGetValue(principalId, out RoleId[]? roles))
    {
      return Task.FromResult<IReadOnlyList<RoleId>>(Array.Empty<RoleId>());
    }

    return Task.FromResult<IReadOnlyList<RoleId>>(roles.ToArray());
  }

  public Task SetRoleIdsAsync(
    PrincipalId principalId,
    IReadOnlyList<RoleId> roleIds,
    CancellationToken cancellationToken = default)
  {
    return WriteMemoryMergeBoundary.WriteAsync(principalId,
      () => SetRoleIdsUnderLockAsync(principalId, roleIds, cancellationToken), cancellationToken);
  }

  public async Task<bool> TrySetRoleIdsAsync(
    PrincipalId principalId,
    IReadOnlyList<RoleId> roleIds,
    Func<Task<bool>> canWrite,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(canWrite);
    bool written = false;
    await WriteMemoryMergeBoundary.WriteAsync(principalId, async () =>
    {
      if (!await canWrite().ConfigureAwait(false)) return;
      await SetRoleIdsUnderLockAsync(principalId, roleIds, cancellationToken).ConfigureAwait(false);
      written = true;
    }, cancellationToken).ConfigureAwait(false);
    return written;
  }

  private Task SetRoleIdsUnderLockAsync(
    PrincipalId principalId,
    IReadOnlyList<RoleId> roleIds,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(roleIds);
    cancellationToken.ThrowIfCancellationRequested();

    RoleId[] snapshot = roleIds.Distinct().ToArray();
    if (snapshot.Length == 0)
    {
      Assignments.TryRemove(principalId, out _);
    }
    else
    {
      Assignments[principalId] = snapshot;
    }

    return Task.CompletedTask;
  }

  public Task<bool> TryClaimFirstAdministratorAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();

    lock (FirstAdminGateLock)
    {
      foreach (RoleId[] roles in Assignments.Values)
      {
        if (roles.Contains(RoleIds.AdministratorRoleId))
        {
          return Task.FromResult(false);
        }
      }

      Assignments[principalId] = [RoleIds.AdministratorRoleId, RoleIds.MemberRoleId];
      return Task.FromResult(true);
    }
  }
}
