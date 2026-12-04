#region Purpose
// Reads the Ask probe on AgentSurfaceState. The button is not gated on IChatClient registration.
#endregion

#region Design
// Task 271 treated "an IChatClient is registered" as configured, which hid Ask in the template.
// Task 289 always registers a relay. Configured means the server status probe said so. Until
// that probe finishes the readiness is Unknown. Task 293: only a server answer of "no key" is
// NotConfigured and shows that environment's setup hint. A 401 is Unauthenticated and any other
// failure is Error with the problem text (ChatReadinessProbe). Ask stays visible in every state.
// WebMCP does not consult this.
// AdminHint: Admin → AI sentence from the probe, or null when this host cannot store a key.
// Problem: Status, title and detail of a failed probe; null unless readiness is Error.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

internal static class CatalogAgentAvailability
{
  public static CatalogAgentReadiness Readiness(AgentSurfaceState agentSurfaceState)
  {
    ArgumentNullException.ThrowIfNull(agentSurfaceState);
    return agentSurfaceState.ChatCatalogAgentReadiness;
  }

  public static string SetupCommand(AgentSurfaceState agentSurfaceState)
  {
    ArgumentNullException.ThrowIfNull(agentSurfaceState);
    return string.IsNullOrWhiteSpace(agentSurfaceState.ChatSetupCommand)
      ? XaiChatDefaults.DeployedSetupHint
      : agentSurfaceState.ChatSetupCommand;
  }

  public static string? AdminHint(AgentSurfaceState agentSurfaceState)
  {
    ArgumentNullException.ThrowIfNull(agentSurfaceState);
    return string.IsNullOrWhiteSpace(agentSurfaceState.ChatAdminHint) ? null : agentSurfaceState.ChatAdminHint;
  }

  public static string? KeyHint(AgentSurfaceState agentSurfaceState)
  {
    ArgumentNullException.ThrowIfNull(agentSurfaceState);
    return string.IsNullOrWhiteSpace(agentSurfaceState.ChatKeyHint) ? null : agentSurfaceState.ChatKeyHint;
  }

  public static string? Problem(AgentSurfaceState agentSurfaceState)
  {
    ArgumentNullException.ThrowIfNull(agentSurfaceState);
    return agentSurfaceState.ChatCatalogAgentReadiness == CatalogAgentReadiness.Error ? agentSurfaceState.ChatProblem : null;
  }
}
