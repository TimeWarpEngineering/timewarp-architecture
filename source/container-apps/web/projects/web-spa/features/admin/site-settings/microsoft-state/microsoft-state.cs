#region Purpose
// Keep manual browser workflows out of the agent action catalog and bind selections to one preview.
#endregion

namespace TimeWarp.Architecture.Features.Admin.SiteSettings;

[StateAccess]
public sealed partial class MicrosoftState : State<MicrosoftState>
{
  public MicrosoftAdministration.DirectoryData? DirectoryData { get; private set; }
  public MicrosoftAdministration.GuideData? GuideData { get; private set; }
  public string? Error { get; private set; }

  public override void Initialize()
  {
    DirectoryData = null;
    GuideData = null;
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
        if (MicrosoftState.DirectoryData is { Rows: { } rows } directoryData)
        {
          MicrosoftState.DirectoryData = directoryData with
          {
            Rows = rows.Select(directoryRow => directoryRow.Key == action.Key ? directoryRow with { Selected = action.Selected } : directoryRow).ToArray()
          };
        }

        return default;
      }
    }
  }

  public static class ReadMicrosoftActionSet
  {
    [TrackAction]
    [CommandPaletteOptOut("Requires the current administrator's browser session and preview.")]
    public sealed class Action : IBaseAction
    {
      public Action(string step, string operation)
      {
        Step = step;
        Operation = operation;
      }

      public string Step { get; }
      public string Operation { get; }
    }

    internal sealed class Handler(IStore store, IJSRuntime jsRuntime) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        MicrosoftAdministration.DirectoryData? directoryData = MicrosoftState.DirectoryData;
        MicrosoftAdministration.GuideData? guideData = MicrosoftState.GuideData;
        MicrosoftState.Initialize();
        try
        {
          await using IJSObjectReference moduleJSObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>(
            "import", cancellationToken, "./js/features/microsoft-administration.js");
          if (action.Step.Length == 0)
          {
            Guid[] selected = directoryData?.Rows?.Where(directoryRow => directoryRow.Selected).Select(directoryRow => directoryRow.Key).ToArray() ?? [];
            MicrosoftState.DirectoryData = await moduleJSObjectReference.InvokeAsync<MicrosoftAdministration.DirectoryData>(
              "request", cancellationToken, MicrosoftAdministration.DirectoryPath, action.Operation,
              directoryData?.Token ?? "", directoryData?.Revision ?? "", selected);
          }
          else
          {
            MicrosoftState.GuideData = await moduleJSObjectReference.InvokeAsync<MicrosoftAdministration.GuideData>(
              "request", cancellationToken, MicrosoftAdministration.ProtocolPath + "?guide=" + Uri.EscapeDataString(action.Step),
              action.Operation, guideData?.Token ?? "", "", Array.Empty<Guid>());
          }
        }
        catch (JSException)
        {
          MicrosoftState.Error = "Could not load Microsoft 365 settings. Check your permissions and deployment configuration, then retry.";
        }
      }
    }
  }
}
