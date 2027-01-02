#region Purpose
// Dispatch the browser exchange without copying private mail into shared state or action snapshots.
#endregion

namespace TimeWarp.Architecture.Features.Developer;

[StateAccess]
public sealed partial class MailExplorerState : State<MailExplorerState>
{
  public override void Initialize() { }

  internal static class ExchangeActionSet
  {
    [CommandPaletteOptOut("Requires the private browser session and the current form.")]
    internal sealed class Action : IBaseAction
    {
      internal MailExplorer.Request Request { get; }
      internal Action<MailExplorer.View?> Receive { get; }

      public Action(MailExplorer.Request request, Action<MailExplorer.View?> receive)
      {
        Request = request;
        Receive = receive;
      }
    }

    internal sealed class Handler(IStore store, IJSRuntime jsRuntime) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ArgumentNullException.ThrowIfNull(action);
        try
        {
          await using IJSObjectReference jsObjectReference = await jsRuntime.InvokeAsync<IJSObjectReference>(
            "import", cancellationToken, "./js/features/mail-explorer.js");
          action.Receive(await jsObjectReference.InvokeAsync<MailExplorer.View>("exchange", cancellationToken,
            MailExplorer.SessionPath, action.Request));
        }
        catch (JSException)
        {
          action.Receive(null);
        }
      }
    }
  }
}
