#region Purpose
// Closes the docked Ask panel, returns it to the docked width, and resets the edit mode.
#endregion

#region Design
// Closing does not end the conversation. The credential and the generation stay, and the
// transcript lives in AskConversationThreads under that generation, so the next open restores the
// same turns until New conversation or expiry. The explicit close uses ClosePanel just like
// the two handlers that learn the assistant is off.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class AgentSurfaceState
{
  #region Design
  // Every close ends automatic editing because WebMCP reads the same mode and could otherwise
  // write without confirmation while the control is hidden. Reopen docked with no stale focus request.
  #endregion
  private void ClosePanel()
  {
    IsPanelOpen = false;
    IsPanelExpanded = false;
    ComposerFocusPending = false;
    AgentEditMode = AgentEditMode.AskBeforeEditing;
  }

  public static class CloseAskPanelActionSet
  {
    [CommandPaletteOptOut("Panel chrome: the open Ask panel owns its close control and Esc; offering it with the panel closed does nothing visible.")]
    public sealed class Action : IBaseAction;

    internal sealed class Handler
    (
      IStore store
    ) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        AgentSurfaceState.ClosePanel();
        return default;
      }
    }
  }
}
