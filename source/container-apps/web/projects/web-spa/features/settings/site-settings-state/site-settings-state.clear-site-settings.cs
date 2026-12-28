#region Purpose
// ClearSiteSettings: drop the cached snapshot on sign-out.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

partial class SiteSettingsState
{
  internal static class ClearSiteSettingsActionSet
  {
    [CommandPaletteOptOut("State reset run by sign-out and session changes.")]
    internal sealed class Action : IBaseAction;

    internal sealed class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        SiteSettingsState.ClearProtectedSnapshot();
        return default;
      }
    }
  }
}
