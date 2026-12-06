#region Purpose
// Portable humanUx JSON an agent can present to its linked human (A2A-shaped handoff).
#endregion

#region Design
// Spec id `timewarp.humanUx/v1`. This is a document the agent shows its operator — not a
// payment prerequisite (locked 104 decision 3: no human required if the agent pays).
// Sample: source/container-apps/web/features/agent-links/human-ux.sample.json
//
// Schema (camelCase JSON):
//   spec        string  — "timewarp.humanUx/v1"
//   kind        string  — "handoff"
//   title       string  — short heading the agent can render
//   summary     string  — one-paragraph explanation
//   link        object  — { agentHumanLinkId, status, agentPrincipalId, humanPrincipalId }
//   human       object? — { displayName, email } optional chrome. GetHumanUx fills
//                         displayName from TimeWarp.Identity.Principal (other assembly).
//                         email is not read from Features.Profiles (TWA0009); the sample
//                         JSON shows the field for agents that already have it.
//   actions     array   — [{ id, label, href }] relative UI links the human can open
//
// GetHumanUx.Response is this document. Agents GET it only for an Approved link they own.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

public sealed class HumanUxLink
{
  [Description("Id of the link.")]
  public AgentHumanLinkId AgentHumanLinkId { get; }
  [Description("Link status.")]
  public string Status { get; }
  [Description("Principal id of the agent.")]
  public PrincipalId AgentPrincipalId { get; }
  [Description("Principal id of the human.")]
  public PrincipalId HumanPrincipalId { get; }

  public HumanUxLink(AgentHumanLinkId agentHumanLinkId, string status, PrincipalId agentPrincipalId, PrincipalId humanPrincipalId)
  {
    AgentHumanLinkId = Guard.Against.Default(agentHumanLinkId);
    Status = Guard.Against.NullOrEmpty(status);
    AgentPrincipalId = Guard.Against.Default(agentPrincipalId);
    HumanPrincipalId = Guard.Against.Default(humanPrincipalId);
  }
}

public sealed class HumanUxHuman
{
  [Description("Name shown for the principal.")]
  public string DisplayName { get; }
  [Description("Email address, when known.")]
  public string? Email { get; }

  public HumanUxHuman(string displayName, string? email)
  {
    DisplayName = Guard.Against.NullOrEmpty(displayName);
    Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
  }
}

public sealed class HumanUxAction
{
  [Description("Id of the action.")]
  public string Id { get; }
  [Description("Text shown for the action.")]
  public string Label { get; }
  [Description("Relative URL of the action.")]
  public string Href { get; }

  public HumanUxAction(string id, string label, string href)
  {
    Id = Guard.Against.NullOrEmpty(id);
    Label = Guard.Against.NullOrEmpty(label);
    Href = Guard.Against.NullOrEmpty(href);
  }
}
