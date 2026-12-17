#region Purpose
// Host adapter: ambient IAgentCallerContext → IAgentPermissionScopeSource for PermissionEvaluator.
#endregion

#region Design
// Task 182-006: keeps PermissionEvaluator free of IAgentCallerContext so evaluator tests avoid
// CS0433 under web-jaribu multi-mode (api + web both define IAgentCallerContext). Scoped;
// same request as AgentCallerContext / PermissionEvaluator.
// A delegated caller (task 409) has no held scopes here: its permissions come only from
// DelegatedPermissionEvaluator, never from the agent's own scopes.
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
    if (agentCaller?.IsDelegated != false || agentCaller.ActorPrincipalId != principalId)
    {
      return null;
    }

    return agentCaller.Scopes;
  }
}
