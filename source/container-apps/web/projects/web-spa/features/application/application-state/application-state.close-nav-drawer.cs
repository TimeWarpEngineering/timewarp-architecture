#region Purpose
// CloseNavDrawer action set: closes the narrow-screen navigation drawer in ApplicationState.
#endregion

#region Design
// Mirrors CloseAskPanel and CloseModal: clears IsNavDrawerOpen when the drawer closes via
// destination click, Escape, backdrop tap, navigation, or widening past 880px. Never alters the
// desktop full/rail preference (IsMenuExpanded, HasShellNavChoice, twe.shellNav).
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class ApplicationState
{
  internal static class CloseNavDrawerActionSet
  {
    [CommandPaletteOptOut("Mobile drawer chrome: the open navigation drawer owns its close control, Esc, backdrop, and navigation; offering it while closed does nothing visible.")]
    internal sealed class Action : IBaseAction;

    internal sealed class Handler
    (
      IStore store
    ) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ApplicationState.IsNavDrawerOpen = false;
        return default;
      }
    }
  }
}
