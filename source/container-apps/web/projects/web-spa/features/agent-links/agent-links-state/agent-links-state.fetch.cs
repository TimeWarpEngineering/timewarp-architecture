#region Purpose
// FetchActionSet: loads the caller's agent-human links via ListAgentHumanLinks.
#endregion

#region Design
// DefaultApiHandler; [TrackAction] drives the page loading indicator.
#endregion

namespace TimeWarp.Architecture.Features.AgentLinks;

using static ListAgentHumanLinks;

partial class AgentLinksState
{
  internal static class FetchActionSet
  {
    [TrackAction]
    [CommandPaletteOptOut("Page/startup data load; the owning page or shell runs it, a person never needs to.")]
    internal sealed class Action : IBaseAction;

    internal sealed class Handler : DefaultApiHandler<Action, Query, Response>
    {
      public Handler(
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
      IPublisher<ClientPipeline> publisher)
        : base(store, webServerApiService, logger, publisher)
      {
      }

      protected override Task<Query?> GetRequest(Action action, CancellationToken cancellationToken) =>
        Task.FromResult<Query?>(new Query());

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        AgentLinksState.HasSnapshot = true;
        AgentLinksState.Items = response.Items;
        return Task.CompletedTask;
      }
    }
  }
}
