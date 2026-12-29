#region Purpose
// Keep manual browser workflows out of the agent action catalog and bind selections to one preview.
#endregion

namespace TimeWarp.Architecture.Features.Admin.DirectorySync;

[StateAccess]
public sealed partial class DirectoryState : State<DirectoryState>
{
  public MicrosoftAdministration.DirectoryData? DirectoryData { get; private set; }
  public string? Error { get; private set; }

  public override void Initialize()
  {
    DirectoryData = null;
    Error = null;
  }

  public static class SelectPersonActionSet
  {
    [CommandPaletteOptOut("The checkbox belongs to a particular directory preview.")]
    public sealed class Action : IBaseAction
    {
      public Action(Guid key, bool selected)
      {
        Key = key;
        Selected = selected;
      }

      public Guid Key { get; }
      public bool Selected { get; }
    }

    internal sealed class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        if (DirectoryState.DirectoryData is { Rows: { } rows } directoryData)
        {
          DirectoryState.DirectoryData = directoryData with
          {
            Rows = rows.Select(directoryRow => directoryRow.Key == action.Key ? directoryRow with { Selected = action.Selected } : directoryRow).ToArray()
          };
        }

        return default;
      }
    }
  }
}
