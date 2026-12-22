#region Purpose
// The set of agent scopes a principal may name at token issuance, and where each one came from.
#endregion

#region Design
// Task 466: identity:read is always approved. Everything else must be on an effective role's
// agent-scope list or granted on the principal. Effective roles are the same set the admin
// Principal page shows (a roleless human resolves to Member; a roleless agent resolves to no
// role). Human permission ids are not consulted. A removed approval does not revoke a token
// already issued.
#endregion

namespace TimeWarp.Architecture.Authorization;

public enum AgentScopeGrantKind
{
  Default = 0,
  Role = 1,
  Principal = 2,
}

public sealed class AgentScopeGrantSource
{
  public AgentScopeGrantSource(AgentScopeGrantKind agentScopeGrantKind, RoleId? roleId)
  {
    AgentScopeGrantKind = agentScopeGrantKind;
    RoleId = roleId;
  }

  public AgentScopeGrantKind AgentScopeGrantKind { get; }

  public RoleId? RoleId { get; }
}

public sealed class ApprovedAgentScope
{
  public ApprovedAgentScope(string scope, IReadOnlyList<AgentScopeGrantSource> sources)
  {
    Scope = scope;
    Sources = sources;
  }

  public string Scope { get; }

  public IReadOnlyList<AgentScopeGrantSource> Sources { get; }
}

public sealed class AgentScopeApprovalSnapshot
{
  public AgentScopeApprovalSnapshot(
    IReadOnlyList<string> principalGrants,
    IReadOnlyList<ApprovedAgentScope> effective)
  {
    PrincipalGrants = principalGrants;
    Effective = effective;
  }

  public IReadOnlyList<string> PrincipalGrants { get; }

  public IReadOnlyList<ApprovedAgentScope> Effective { get; }

  public bool IsApproved(string scope) =>
    Effective.Any(approvedAgentScope => string.Equals(approvedAgentScope.Scope, scope, StringComparison.Ordinal));
}

public interface IAgentScopeApproval
{
  Task<AgentScopeApprovalSnapshot> GetSnapshotAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default);
}
