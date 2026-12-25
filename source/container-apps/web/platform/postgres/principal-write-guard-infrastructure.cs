#region Purpose
// Serialize account-owned writes with retirement, including writes that began before the merge.
#endregion

#region Design
// Share locks live until commit and allow concurrent writers. Merges take exclusive locks in
// database id order before reading either account's credentials. The owner may already have
// started a transaction for several features, in which case it owns retries and commit too.
#endregion

namespace TimeWarp.Architecture.Persistence;

internal static class PrincipalWriteGuard
{
  public static async Task<TResult> ExecuteAsync<TResult>(
    PostgresDbContext postgresDbContext,
    PrincipalId principalId,
    Func<Task<TResult>> write,
    CancellationToken cancellationToken)
  {
    TResult result = default!;
    Func<Task> apply = async () => result = await write().ConfigureAwait(false);
    await ExecuteAsync(postgresDbContext, principalId, apply, cancellationToken).ConfigureAwait(false);
    return result;
  }

  public static Task ExecuteAsync(
    PostgresDbContext postgresDbContext,
    PrincipalId principalId,
    Func<Task> write,
    CancellationToken cancellationToken,
    PrincipalId? mergeTargetPrincipalId = null,
    Func<PrincipalId, Task>? redirect = null)
  {
    async Task GuardedWriteAsync()
    {
      if (mergeTargetPrincipalId is { } targetPrincipalId)
      {
        await postgresDbContext.Database.ExecuteSqlAsync(
          $"""
          SELECT "Id" FROM identity.principals
          WHERE "Id" IN ({principalId.Value}, {targetPrincipalId.Value}) ORDER BY "Id" FOR UPDATE
          """, cancellationToken).ConfigureAwait(false);
      }
      else
      {
        List<Guid?> destinations = await postgresDbContext.Database.SqlQuery<Guid?>(
          $"""
          SELECT "MergedIntoPrincipalId" AS "Value" FROM identity.principals
          WHERE "Id" = {principalId.Value} FOR SHARE
          """).ToListAsync(cancellationToken).ConfigureAwait(false);
        if (destinations.Count > 0 && destinations[0] is not null)
        {
          if (redirect is null)
          {
            throw new MergedAccountException();
          }

          await redirect(PrincipalId.From(destinations[0]!.Value)).ConfigureAwait(false);
          return;
        }
      }

      await write().ConfigureAwait(false);
    }

    if (postgresDbContext.Database.CurrentTransaction is not null)
    {
      return GuardedWriteAsync();
    }

    return postgresDbContext.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
    {
      postgresDbContext.ChangeTracker.Clear();
      await using IDbContextTransaction dbContextTransaction = await postgresDbContext.Database
        .BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
      await GuardedWriteAsync().ConfigureAwait(false);
      await dbContextTransaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    });
  }
}
