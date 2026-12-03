#region Purpose
// OpenNavDrawer action set: opens the narrow-screen navigation drawer in ApplicationState.
#endregion

#region Design
// Below 880px FluentLayout hides the navigation column and opens it in FluentLayoutHamburger's
// modal drawer. Opening and closing stay TimeWarp.State actions without touching the desktop
// full/rail preference (IsMenuExpanded, HasShellNavChoice, twe.shellNav). Opted out of the
// command palette because desktop already shows the sidebar and Ctrl-K lists every page directly.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class ApplicationState
{
  internal static class OpenNavDrawerActionSet
  {
    [CommandPaletteOptOut("Mobile drawer chrome: opens the narrow-screen navigation drawer from the app-bar menu button; desktop keeps the sidebar visible and Ctrl-K already lists every page.")]
    internal sealed class Action : IBaseAction;

    internal sealed class Handler
    (
      IStore store
    ) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ApplicationState.IsNavDrawerOpen = true;
        return default;
      }
    }
  }
}
