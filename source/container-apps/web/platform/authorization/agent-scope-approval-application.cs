#region Purpose
// Unions identity:read, effective-role agent scopes, and principal agent-scope grants.
#endregion

#region Design
// Task 466: role scopes come from IEffectiveRolesResolver, not the raw stored list, so a
// roleless human is Member and a roleless agent has no role. A custom role id the resolver drops does not
// approve anything. Principal grants are ordered with AgentScopeOrder. Effective scopes follow
// AgentScopes.All. Scoped because the EF stores are scoped; the in-memory stores are singletons
// and can still be consumed from a scope.
#endregion

namespace TimeWarp.Architecture.Authorization;

public sealed class AgentScopeApproval : IAgentScopeApproval
{
  private readonly IEffectiveRolesResolver EffectiveRolesEffectiveRolesResolver;
  private readonly IRoleAgentScopeStore RoleAgentScopeStore;
  private readonly IPrincipalAgentScopeStore PrincipalAgentScopeStore;

  public AgentScopeApproval(
    IEffectiveRolesResolver effectiveRolesResolver,
    IRoleAgentScopeStore roleAgentScopeStore,
    IPrincipalAgentScopeStore principalAgentScopeStore)
  {
    EffectiveRolesEffectiveRolesResolver = effectiveRolesResolver ?? throw new ArgumentNullException(nameof(effectiveRolesResolver));
    RoleAgentScopeStore = roleAgentScopeStore ?? throw new ArgumentNullException(nameof(roleAgentScopeStore));
    PrincipalAgentScopeStore = principalAgentScopeStore ?? throw new ArgumentNullException(nameof(principalAgentScopeStore));
  }

  public async Task<AgentScopeApprovalSnapshot> GetSnapshotAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default)
  {
    IReadOnlyList<RoleId> roleIds = await EffectiveRolesEffectiveRolesResolver
      .GetEffectiveRoleIdsAsync(principalId, cancellationToken)
      .ConfigureAwait(false);
    IReadOnlyDictionary<RoleId, IReadOnlyList<string>> byRole = await RoleAgentScopeStore
      .GetScopesForRolesAsync(roleIds, cancellationToken)
      .ConfigureAwait(false);
    IReadOnlyList<string> storedGrants = await PrincipalAgentScopeStore
      .GetScopesAsync(principalId, cancellationToken)
      .ConfigureAwait(false);

    List<string> principalGrants = AgentScopeOrder.OrderKnown(storedGrants);
    List<ApprovedAgentScope> effective = [];
    foreach (string scope in AgentScopes.All)
    {
      List<AgentScopeGrantSource> sources = [];
      if (string.Equals(scope, AgentScopes.IdentityRead, StringComparison.Ordinal))
      {
        sources.Add(new AgentScopeGrantSource(AgentScopeGrantKind.Default, null));
      }

      foreach (RoleId roleId in roleIds)
      {
        if (byRole.TryGetValue(roleId, out IReadOnlyList<string>? granted)
          && granted.Contains(scope, StringComparer.Ordinal))
        {
          sources.Add(new AgentScopeGrantSource(AgentScopeGrantKind.Role, roleId));
        }
      }

      if (principalGrants.Contains(scope, StringComparer.Ordinal))
      {
        sources.Add(new AgentScopeGrantSource(AgentScopeGrantKind.Principal, null));
      }

      if (sources.Count > 0)
      {
        effective.Add(new ApprovedAgentScope(scope, sources));
      }
    }

    return new AgentScopeApprovalSnapshot(principalGrants, effective);
  }
}
