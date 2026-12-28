#region Purpose
// Runs one Ctrl-K palette row: navigate to a page through RouteState, or execute a derived command through the store.
#endregion

#region Design
// Called by the CommandPalette component after it closes the modal (pages sequence dispatches;
// handlers do not nest). Navigation goes through RouteState.ChangeRoute — the same state path
// NavMenu-driven pages use — so breadcrumbs and NotificationState's clear-on-navigation apply.
// List my feedback opens the page up front so a late response cannot move the user.
// On that page the command refreshes the list through the normal command path.
// Commands go through ActionRosterEntry.Execute(store, ct) (task 301): the generated, reflection-free
// call of the action's State.Method, which runs the action through the normal pipeline. Outcomes
// therefore land where that action already reports them — the shell NotificationState region
// (TWA0025) — and a command the roster no longer knows (or can no longer run without arguments) is
// reported there too, never in a palette-local bar.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class CommandPaletteRunner
{
  public static async Task RunAsync
  (
    CommandPaletteRow commandPaletteRow,
    IStore store,
    string currentPath,
    IEnumerable<ActionRosterEntry> actions,
    CancellationToken cancellationToken
  )
  {
    switch (commandPaletteRow.CommandPaletteRowKind)
    {
      case CommandPaletteRowKind.Page:
        await store.GetState<RouteState>().ChangeRoute(commandPaletteRow.Target, externalCancellationToken: cancellationToken);
        break;

      case CommandPaletteRowKind.Command:
        ActionRosterEntry? actionRosterEntry = actions.FirstOrDefault(actionRosterEntry => actionRosterEntry.Name == commandPaletteRow.Target);
        if (actionRosterEntry?.Execute is null)
        {
          await store.GetState<NotificationState>().AddNotification
          (
            MessageBarIntent.Warning,
            $"{commandPaletteRow.Name} is no longer available.",
            externalCancellationToken: cancellationToken
          );
          return;
        }

#if postgres
        if (actionRosterEntry.Name == "Feedback.ListMyFeedback" && !PageAgentScope.Matches("/Feedback", currentPath))
        {
          await store.GetState<RouteState>().ChangeRoute("/Feedback", externalCancellationToken: cancellationToken);
          return;
        }
#else
        _ = currentPath;
#endif

        await actionRosterEntry.Execute(store, cancellationToken);
        break;
      default:
        break;
    }
  }
}
