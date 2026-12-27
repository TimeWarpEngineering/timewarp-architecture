#region Purpose
// Sets whether this conversation asks before editing or edits automatically.
#endregion

#region Design
// One mode for both drivers. The panel rebuilds its in-app functions when the mode changes (after
// any running turn finishes), because the approval wrapper is chosen when the functions are
// created; an unwrapped function refuses if the mode has gone back to Ask meanwhile. WebMCP reads
// the mode again at invoke time. See ClosePanel and NewConversation for the reset points.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class AgentSurfaceState
{
  public static class SetEditModeActionSet
  {
    public sealed class Action : IBaseAction
    {
      public AgentEditMode AgentEditMode { get; }

      public Action(AgentEditMode agentEditMode)
      {
        AgentEditMode = agentEditMode;
      }
    }

    internal sealed class Handler
    (
      IStore store
    ) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        AgentSurfaceState.AgentEditMode = action.AgentEditMode;
        return default;
      }
    }
  }
}
