#region Purpose
// Port for agent scopes granted directly on a principal, on top of its roles.
#endregion

#region Design
// Task 466: the admin Principal page replaces this list. Issuance unions it with identity:read
// and the principal's role agent scopes. The store is a dumb replace-set. In-memory by default;
// PostgresDbModule swaps in EfPrincipalAgentScopeStore when connected.
#endregion

namespace TimeWarp.Architecture.Authorization;

using TimeWarp.Identity;

public interface IPrincipalAgentScopeStore
{
  Task<IReadOnlyList<string>> GetScopesAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default);

  Task SetScopesAsync(
    PrincipalId principalId,
    IReadOnlyList<string> scopes,
    CancellationToken cancellationToken = default);
}
