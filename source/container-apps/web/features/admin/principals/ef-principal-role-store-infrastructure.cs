#region Purpose
// EF Core IPrincipalRoleStore: durable principal→role grants behind the postgres flag.
#endregion

#region Design
// Conditional replacement locks the assignment table until commit. This conflicts with other
// writers across targets but allows reads. Under READ COMMITTED the next statement sees the winner.
// Task 147-006: mirrors EfPrincipalStore dual-mode — host-owned, library stays free of roles.
// Semantics match InMemoryPrincipalRoleStore:
//   - Get: empty list when no rows (the resolver applies the human Member default, not this store)
//   - Set: replace-set (delete all for principal, insert Distinct role ids); empty clears
//   - TryClaimFirstAdministrator: Serializable transaction — Any Administrator row? no → write
//     Administrator+Member for this principal. Concurrent claims: one wins, others see the row.
//     The whole transaction runs inside Database.CreateExecutionStrategy().ExecuteAsync (task 255):
//     PostgresRetryPolicy rejects a user transaction outside it, and a transient failure (dropped
//     connection, or 40001 serialization failure from a concurrent claim) replays begin → read →
//     write → commit. The replay re-reads "Administrator exists?" inside its own transaction, so a
//     losing concurrent claim retries into `false` instead of throwing. Retries after the first
//     attempt clear the change tracker so stale Added/accepted rows from the failed attempt cannot
//     collide with the replay. Known edge: a commit that reached the server but whose ack was lost
//     replays into "Administrator exists" and returns false for the principal that actually won —
//     the grant is durable either way and the next sign-in resolves the role correctly.
// Scoped lifetime: depends on scoped PostgresDbContext. InMemoryIdentityStoresModule still
// registers singleton InMemoryPrincipalRoleStore; PostgresDbModule replaces when connected.
// Reads AsNoTracking. Set uses a single SaveChanges after remove+add.
// TryClaimFirstAdministratorAsync: the retrying execution strategy rejects a bare BeginTransaction,
// and a retry must replay the whole unit (begin → read → write → commit), never resume
// mid-transaction.
// TryClaimFirstAdministratorAsync: A failed attempt may have left this claim's rows tracked (added,
// or accepted after a SaveChanges whose commit then failed); drop them so the replay starts clean.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals.Infrastructure;

public sealed class EfPrincipalRoleStore : IPrincipalRoleStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfPrincipalRoleStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task<IReadOnlyList<RoleId>> GetRoleIdsAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();

    List<RoleId> roles = await PostgresDbContext.Set<PrincipalRoleAssignment>()
      .AsNoTracking()
      .Where(principalRoleAssignment => principalRoleAssignment.PrincipalId == principalId)
      .Select(principalRoleAssignment => principalRoleAssignment.RoleId)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

    return roles;
  }

  public async Task SetRoleIdsAsync(
    PrincipalId principalId,
    IReadOnlyList<RoleId> roleIds,
    CancellationToken cancellationToken = default)
  {
    await PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, principalId,
      () => SetRoleIdsUnderLockAsync(principalId, roleIds, cancellationToken), cancellationToken).ConfigureAwait(false);
  }

  public Task<bool> TrySetRoleIdsAsync(
    PrincipalId principalId,
    IReadOnlyList<RoleId> roleIds,
    Func<Task<bool>> canWrite,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(canWrite);
    return PrincipalWriteGuard.ExecuteAsync(PostgresDbContext, principalId, async () =>
    {
      await PostgresDbContext.Database.ExecuteSqlAsync(
        $"LOCK TABLE identity.principal_roles IN SHARE ROW EXCLUSIVE MODE", cancellationToken).ConfigureAwait(false);
      if (!await canWrite().ConfigureAwait(false)) return false;
      await SetRoleIdsUnderLockAsync(principalId, roleIds, cancellationToken).ConfigureAwait(false);
      return true;
    }, cancellationToken);
  }

  private async Task SetRoleIdsUnderLockAsync(
    PrincipalId principalId,
    IReadOnlyList<RoleId> roleIds,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(roleIds);
    cancellationToken.ThrowIfCancellationRequested();

    List<PrincipalRoleAssignment> existing = await PostgresDbContext.Set<PrincipalRoleAssignment>()
      .Where(principalRoleAssignment => principalRoleAssignment.PrincipalId == principalId)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

    if (existing.Count > 0)
    {
      PostgresDbContext.Set<PrincipalRoleAssignment>().RemoveRange(existing);
    }

    RoleId[] distinct = roleIds.Distinct().ToArray();
    foreach (RoleId roleId in distinct)
    {
      PostgresDbContext.Set<PrincipalRoleAssignment>().Add(PrincipalRoleAssignment.Create(principalId, roleId));
    }

    await PostgresDbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task<bool> TryClaimFirstAdministratorAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();

    IExecutionStrategy executionStrategy = PostgresDbContext.Database.CreateExecutionStrategy();
    int attempt = 0;
    return await executionStrategy.ExecuteAsync(
      async () =>
      {
        if (attempt++ > 0)
        {
          PostgresDbContext.ChangeTracker.Clear();
        }

        await using IDbContextTransaction dbContextTransaction = await PostgresDbContext.Database
          .BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken)
          .ConfigureAwait(false);

        bool administratorExists = await PostgresDbContext.Set<PrincipalRoleAssignment>()
          .AsNoTracking()
          .AnyAsync(principalRoleAssignment => principalRoleAssignment.RoleId == RoleIds.AdministratorRoleId, cancellationToken)
          .ConfigureAwait(false);

        if (administratorExists)
        {
          await dbContextTransaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
          return false;
        }

        await SetRoleIdsAsync(principalId, [RoleIds.AdministratorRoleId, RoleIds.MemberRoleId], cancellationToken)
          .ConfigureAwait(false);

        await dbContextTransaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return true;
      }
    ).ConfigureAwait(false);
  }
}
