#region Purpose
// Test helper that approves agent scopes on a principal before token issuance.
#endregion

#region Design
// Issuance accepts only identity:read until an admin approves more. Existing
// agent-token tests name feedback, credential, and demo scopes, so they grant those on the
// principal through this helper before they ask. identity:read is always approved and is
// not stored. The helper merges with grants already stored so a second call does not drop
// the first. It opens a scope because the postgres store is scoped.
#endregion

namespace TimeWarp.Architecture.Testing;

public static class AgentScopeApprovals
{
  public static async Task ApproveAsync(
    IServiceProvider serviceProvider,
    PrincipalId principalId,
    IEnumerable<string> scopes,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(serviceProvider);
    ArgumentNullException.ThrowIfNull(scopes);

    string[] grants = scopes
      .Where(scope => !string.Equals(scope, AgentScopes.IdentityRead, StringComparison.Ordinal))
      .Distinct(StringComparer.Ordinal)
      .ToArray();
    if (grants.Length == 0)
    {
      return;
    }

    using IServiceScope serviceScope = serviceProvider.CreateScope();
    IPrincipalAgentScopeStore principalAgentScopeStore = serviceScope.ServiceProvider.GetRequiredService<IPrincipalAgentScopeStore>();
    IReadOnlyList<string> existing = await principalAgentScopeStore.GetScopesAsync(principalId, cancellationToken).ConfigureAwait(false);
    string[] merged = existing.Concat(grants).Distinct(StringComparer.Ordinal).ToArray();
    await principalAgentScopeStore.SetScopesAsync(principalId, merged, cancellationToken).ConfigureAwait(false);
  }
}
