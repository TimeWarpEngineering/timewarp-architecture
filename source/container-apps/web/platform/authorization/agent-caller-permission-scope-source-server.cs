#region Purpose
// Host adapter: ambient IAgentCallerContext → IAgentPermissionScopeSource for PermissionEvaluator.
#endregion

#region Design
// Task 182-006: keeps PermissionEvaluator free of IAgentCallerContext so evaluator tests avoid
// CS0433 under web-jaribu multi-mode (api + web both define IAgentCallerContext). Scoped;
// same request as AgentCallerContext / PermissionEvaluator.
#endregion

namespace TimeWarp.Architecture.Authorization;

internal sealed class AgentCallerPermissionScopeSource : IAgentPermissionScopeSource
{
  private readonly IAgentCallerContext AgentCallerContext;

  public AgentCallerPermissionScopeSource(IAgentCallerContext agentCallerContext)
  {
    AgentCallerContext = agentCallerContext
      ?? throw new ArgumentNullException(nameof(agentCallerContext));
  }

  public IReadOnlyList<string>? GetHeldScopesFor(PrincipalId principalId)
  {
    AgentCaller? agentCaller = AgentCallerContext.GetCurrentCaller();
    if (agentCaller is null || agentCaller.PrincipalId != principalId)
    {
      return null;
    }

    return agentCaller.Scopes;
  }
}
