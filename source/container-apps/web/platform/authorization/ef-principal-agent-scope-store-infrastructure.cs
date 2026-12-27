#region Purpose
// EF Core IPrincipalAgentScopeStore: durable principal → agent-scope grants.
#endregion

#region Design
// Task 466: replace-set, scoped on PostgresDbContext. PostgresDbModule swaps this in for the
// in-memory store when a connection string is present.
#endregion

namespace TimeWarp.Architecture.Authorization;

public sealed class EfPrincipalAgentScopeStore : IPrincipalAgentScopeStore
{
  private readonly PostgresDbContext PostgresDbContext;

  public EfPrincipalAgentScopeStore(PostgresDbContext postgresDbContext)
  {
    PostgresDbContext = postgresDbContext ?? throw new ArgumentNullException(nameof(postgresDbContext));
  }

  public async Task<IReadOnlyList<string>> GetScopesAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default)
  {
    cancellationToken.ThrowIfCancellationRequested();

    List<string> scopes = await PostgresDbContext.Set<PrincipalAgentScopeGrant>()
      .AsNoTracking()
      .Where(principalAgentScopeGrant => principalAgentScopeGrant.PrincipalId == principalId)
      .Select(principalAgentScopeGrant => principalAgentScopeGrant.Scope)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

    return scopes;
  }

  public async Task SetScopesAsync(
    PrincipalId principalId,
    IReadOnlyList<string> scopes,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(scopes);
    cancellationToken.ThrowIfCancellationRequested();

    List<PrincipalAgentScopeGrant> existing = await PostgresDbContext.Set<PrincipalAgentScopeGrant>()
      .Where(principalAgentScopeGrant => principalAgentScopeGrant.PrincipalId == principalId)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);

    if (existing.Count > 0)
    {
      PostgresDbContext.Set<PrincipalAgentScopeGrant>().RemoveRange(existing);
    }

    foreach (string scope in scopes.Distinct(StringComparer.Ordinal))
    {
      PostgresDbContext.Set<PrincipalAgentScopeGrant>().Add(PrincipalAgentScopeGrant.Create(principalId, scope));
    }

    await PostgresSave.SaveAsync(PostgresDbContext, cancellationToken).ConfigureAwait(false);
  }
}
