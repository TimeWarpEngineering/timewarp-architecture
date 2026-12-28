#region Purpose
// Refresh the editor snapshot and the visible footer together after a successful save.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

using static UpdateFooterLinks;

partial class SiteSettingsState
{
  public static class UpdateFooterLinksActionSet
  {
    [CommandPaletteOptOut("The footer editor submits the complete ordered draft and its loaded version.")]
    [TrackAction]
    public sealed class Action : IBaseAction
    {
      public Action(Command command)
      {
        Command = command;
      }

      public Command Command { get; }
    }

    internal sealed class Handler : DefaultApiHandler<Action, Command, Response>
    {
      public Handler
      (
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher
      ) : base(store, webServerApiService, logger, publisher)
      {
      }

      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        return Task.FromResult<Command?>(action.Command);
      }

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        SiteSettingsState.PublishedFooterLinks = response.Links.Where(footerLink => footerLink.Address.Length > 0).ToArray();
        SiteSettingsState.ReviseSiteSettings(footerLinks: response.Links, version: response.Version);
        await Publisher.Publish
        (
          new OutcomeNotification(MessageBarIntent.Success, "Footer links saved."),
          cancellationToken
        );
      }
    }
  }
}
