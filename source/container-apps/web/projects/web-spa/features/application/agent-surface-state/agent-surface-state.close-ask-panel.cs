#region Purpose
// Closes the docked Ask panel, returns it to the docked width, and resets the edit mode.
#endregion

#region Design
// Closing does not end the conversation. The credential and the generation stay, and the
// transcript lives in AskConversationThreads under that generation, so the next open restores the
// same turns until New conversation or expiry. The edit mode does not stay: it returns to
// AskBeforeEditing. EditMode is one value both drivers read (the in-app chat and WebMCP), so
// Automatically edit would otherwise keep removing the WebMCP confirm bar after the person stopped
// watching the panel. Automatic is bounded to an open panel. Expand is cleared so the next open
// docks beside the page instead of covering it. An unconsumed composer focus request is dropped.
// A live microphone is stopped here. Idle close does not import ask-ai.js, so a test host whose
// JavaScript runtime returns nothing still closes.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class AgentSurfaceState
{
  public static class CloseAskPanelActionSet
  {
    [CommandPaletteOptOut("Panel chrome: the open Ask panel owns its close control and Esc; offering it with the panel closed does nothing visible.")]
    public sealed class Action : IBaseAction;

    internal sealed class Handler
    (
      IStore store,
      IJSRuntime jsRuntime
    ) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        await AgentSurfaceState.ReleaseVoiceCaptureAsync(jsRuntime);
        AgentSurfaceState.IsPanelOpen = false;
        AgentSurfaceState.IsPanelExpanded = false;
        AgentSurfaceState.ComposerFocusPending = false;
        AgentSurfaceState.AgentEditMode = AgentEditMode.AskBeforeEditing;
      }
    }
  }
}
