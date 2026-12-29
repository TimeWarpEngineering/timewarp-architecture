#region Purpose
// Track the current registration guide response independently of the directory preview.
#endregion

#region Design
// The one-use grant cookie belongs to the browser. The guide must send it on the protocol
// request even when the component runs in an interactive server circuit.
#endregion

namespace TimeWarp.Architecture.Features.Admin.SiteSettings;

public enum GuideStep { Start, Plan, Apply, AuthorizationFailed, Denied, Forbidden, Failed, Expired, Cancelled, Result }
internal static class GuideSteps
{
  internal static string UrlValue(GuideStep guideStep) =>
    guideStep == GuideStep.AuthorizationFailed ? "authorization-failed" : guideStep.ToString().ToLowerInvariant();

  internal static GuideStep Parse(string? value) => Enum.GetValues<GuideStep>()
    .FirstOrDefault(guideStep => string.Equals(UrlValue(guideStep), value, StringComparison.OrdinalIgnoreCase));
}

public enum GuideOperation { Load, Plan, Apply, Cancel }

[StateAccess]
public sealed partial class MicrosoftState : State<MicrosoftState>
{
  public MicrosoftAdministration.GuideData? GuideData { get; private set; }
  public string? Error { get; private set; }

  public override void Initialize()
  {
    GuideData = null;
    Error = null;
  }

  public static class ReadMicrosoftActionSet
  {
    [TrackAction]
    [CommandPaletteOptOut("Requires the current administrator's browser session and preview.")]
    public sealed class Action : IBaseAction
    {
      public Action(GuideStep guideStep, GuideOperation guideOperation)
      {
        GuideStep = guideStep;
        GuideOperation = guideOperation;
      }

      public GuideStep GuideStep { get; }
      public GuideOperation GuideOperation { get; }
    }

    internal sealed class Handler(IStore store, IJSRuntime jsRuntime) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        MicrosoftAdministration.GuideData? guideData = MicrosoftState.GuideData;
        MicrosoftState.Initialize();
        try
        {
          await using IJSObjectReference moduleJSObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>(
            "import", cancellationToken, "./js/features/microsoft-administration.js");
          string step = GuideSteps.UrlValue(action.GuideStep);
          MicrosoftState.GuideData = await moduleJSObjectReference.InvokeAsync<MicrosoftAdministration.GuideData>(
            "request", cancellationToken, MicrosoftAdministration.ProtocolPath + "?guide=" + step,
            action.GuideOperation == GuideOperation.Load ? "" : action.GuideOperation.ToString().ToLowerInvariant(), guideData?.Token ?? "");
        }
        catch (JSException)
        {
          MicrosoftState.Error = "Could not load Microsoft 365 settings. Check your permissions and deployment configuration, then retry.";
        }
      }
    }
  }
}
