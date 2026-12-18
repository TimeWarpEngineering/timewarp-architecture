#region Purpose
// Whether the derived Ctrl-K Ask row (AgentSurface.OpenAskPanel) is offered: only while the assistant is on.
#endregion

#region Design
// Task 635. The palette derives its command rows from ActionRoster, so the Ask row would stay on a
// site whose administrator turned the assistant off. CommandPaletteState.Open filters the roster
// through Offered before it builds rows: every other action passes, and OpenAskPanel passes only
// while AgentSurfaceState.AssistantEnabled is true. AskAssistantDisplayOverride stays display-only.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class AskRow
{
  public static bool Offered(ActionRosterEntry actionRosterEntry, AgentSurfaceState agentSurfaceState)
  {
    ArgumentNullException.ThrowIfNull(actionRosterEntry);
    ArgumentNullException.ThrowIfNull(agentSurfaceState);
    return agentSurfaceState.AssistantEnabled
      || actionRosterEntry.ActionType != typeof(AgentSurfaceState.OpenAskPanelActionSet.Action);
  }
}
