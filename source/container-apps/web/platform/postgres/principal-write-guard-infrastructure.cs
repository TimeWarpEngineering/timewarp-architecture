#region Purpose
// Serialize account-owned writes with retirement, including writes that began before the merge.
#endregion

#region Design
// Role definition edits through IRoleStore.ExecuteRoleWriteAsync and role assignments
// share the principal_roles table lock so neither can invalidate the other's lockout check.
// Share locks live until commit and allow concurrent writers. Merges take exclusive locks in
// database id order before reading either account's credentials. The owner may already have
// started a transaction for several features, in which case it owns retries and commit too.
#endregion

namespace TimeWarp.Architecture.Persistence;

internal static class PrincipalWriteGuard
{
  internal static Task LockRoleWritesAsync(PostgresDbContext postgresDbContext, CancellationToken cancellationToken) =>
    postgresDbContext.Database.ExecuteSqlAsync(
      $"LOCK TABLE identity.principal_roles IN SHARE ROW EXCLUSIVE MODE", cancellationToken);

  private sealed record Successor(Guid Root, Guid Survivor);

  public static async Task<IReadOnlyDictionary<PrincipalId, PrincipalId>> ResolveSuccessorsAsync(
    PostgresDbContext postgresDbContext, IReadOnlyCollection<PrincipalId> ids, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(ids);
    if (ids.Count == 0) return new Dictionary<PrincipalId, PrincipalId>();
    Guid[] roots = [.. ids.Select(principalId => principalId.Value)];
    List<Successor> survivors = await postgresDbContext.Database.SqlQuery<Successor>(
      $"""
      WITH RECURSIVE chain(root, id) AS (
        SELECT id, id FROM unnest({roots}) AS roots(id)
        UNION
        SELECT chain.root, p."MergedIntoPrincipalId" FROM chain
        JOIN identity.principals p ON p."Id" = chain.id
        WHERE p."MergedIntoPrincipalId" IS NOT NULL
      )
      SELECT chain.root AS "Root", chain.id AS "Survivor" FROM chain
      LEFT JOIN identity.principals p ON p."Id" = chain.id
      WHERE p."MergedIntoPrincipalId" IS NULL
      """).ToListAsync(cancellationToken).ConfigureAwait(false);
    if (survivors.Count != roots.Distinct().Count()) throw new InvalidOperationException("Account merge cycle detected.");
    return survivors.ToDictionary(successor => PrincipalId.From(successor.Root), successor => PrincipalId.From(successor.Survivor));
  }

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

    return PostgresSave.ExecuteAsync(postgresDbContext, () =>
    {
      postgresDbContext.ChangeTracker.Clear();
      return GuardedWriteAsync();
    }, cancellationToken);
  }
}
