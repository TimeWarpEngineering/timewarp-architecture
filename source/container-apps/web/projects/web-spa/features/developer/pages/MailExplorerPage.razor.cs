#region Purpose
// Keep private mail in this component only. Refresh reads the current browser session.
#endregion

namespace TimeWarp.Architecture.Features.Developer;

[Page("/Developer/MailExplorer", Policy = PermissionIds.AdminAccess, Navigable = true, Description = "Inspect Development mail and simulate replies locally.")]
[Nav(NavGroup.Developer, Order = 5)]
[Authorize(Policy = PermissionIds.AdminAccess)]
partial class MailExplorerPage
{
  private const string PreviewPolicy = """
    <!doctype html><meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'"><body inert>
    """;
  private MailExplorer.View? View;
  private Guid? Selected;
  private bool Inbox;
  private bool Busy;
  private bool Composing;
  private bool InvalidToken;
  private string Address = "";
  private string Subject = "";
  private string Body = "";
  private string? Error;

  protected override async Task OnInitializedAsync()
  {
    await base.OnInitializedAsync();
    if (RendererInfo.IsInteractive) await RunAsync(new(MailExplorer.Operation.Read));
  }

  private void Choose(MailExplorer.Message? message)
  {
    Selected = message?.Parent ?? message?.Key;
    Composing = false;
    InvalidToken = false;
    Address = View?.Messages.FirstOrDefault(message => message.Key == Selected)?.To ?? "";
    Subject = "";
    Body = "";
  }

  private void Folder(bool inbox)
  {
    Inbox = inbox;
    Choose(View?.Messages.LastOrDefault(message => message.Parent.HasValue == Inbox));
  }

  private async Task RunAsync(MailExplorer.Request request)
  {
    if (Busy) return;
    Busy = true;
    Error = null;
    try
    {
      await MailExplorerState.Exchange(request, view => View = view);
      if (View is null)
      {
        Error = "Mail Explorer requires a Development site and an administrator session.";
      }

      if (View?.Notice is null && request.Operation != MailExplorer.Operation.Replay)
        Folder(request.Operation == MailExplorer.Operation.Reply);
    }
    catch (Exception exception) when (exception is JSException or System.Text.Json.JsonException or TaskCanceledException)
    {
      View = null;
      Choose(null);
      Error = "Mail Explorer requires a Development site and an administrator session.";
    }
    finally
    {
      Busy = false;
    }
  }
}
