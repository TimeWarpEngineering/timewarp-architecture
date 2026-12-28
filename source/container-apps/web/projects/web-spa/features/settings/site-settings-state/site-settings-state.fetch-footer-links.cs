#region Purpose
// Load the public links independently of the protected administrator snapshot.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

using static GetFooterLinks;

partial class SiteSettingsState
{
  internal sealed class FooterLinksRefreshHandler(IStore store) : INotificationHandler<PostPipelineNotification>
  {
    public async ValueTask Handle(PostPipelineNotification postPipelineNotification, CancellationToken cancellationToken)
    {
      if (postPipelineNotification.Request is ApplicationState.ResetStoreActionSet.Action)
      {
        await store.GetState<SiteSettingsState>().FetchFooterLinks(cancellationToken);
      }
    }
  }

  public static class FetchFooterLinksActionSet
  {
    [CommandPaletteOptOut("Page/startup data load; the owning page or shell runs it, a person never needs to.")]
    public sealed class Action : IBaseAction;

    internal sealed class Handler : ApiHandler<Action, Query, Response>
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

      protected override bool HandleRequestExceptions => true;

      protected override Task<Query?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        return Task.FromResult<Query?>(new Query());
      }

      protected override Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken) =>
        Task.CompletedTask;

      protected override Task HandleFileResponse(FileResponse fileResponse, CancellationToken cancellationToken) =>
        Task.CompletedTask;

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        SiteSettingsState.PublishedFooterLinks = response.Links;
        return Task.CompletedTask;
      }
    }
  }
}
