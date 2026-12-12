#region Purpose
// ListChatTargetModels: asks the site list-models endpoint and stores ids without the API key.
#endregion

#region Design
// The action holds the endpoint and optional pasted key for the request. HandleSuccess stores
// the ids against that endpoint so the editor hides them when the person picks another
// provider. The palette is opted out because the body may carry a secret.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Ai;

using static ListChatTargetModels;

partial class ChatTargetState
{
  public static class ListChatTargetModelsActionSet
  {
    [TrackAction]
    [CommandPaletteOptOut("May send a pasted API key from Admin → AI. The palette must not take the key.")]
    public sealed class Action : IBaseAction
    {
      public Action(string endpoint, string? apiKey)
      {
        Endpoint = endpoint;
        ApiKey = apiKey;
      }

      public string Endpoint { get; }

      public string? ApiKey { get; }
    }

    internal sealed class Handler : DefaultApiHandler<Action, Command, Response>
    {
      private string ListedForEndpoint = "";

      public Handler(
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher,
        IValidator<Command>? validator = null,
        AuthenticationStateProvider? authenticationStateProvider = null)
        : base(store, webServerApiService, logger, publisher, validator, authenticationStateProvider)
      {
      }

      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        _ = cancellationToken;
        ListedForEndpoint = action.Endpoint;
        return Task.FromResult<Command?>(
          new Command
          {
            Endpoint = action.Endpoint,
            ApiKey = string.IsNullOrWhiteSpace(action.ApiKey) ? null : action.ApiKey
          });
      }

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        _ = cancellationToken;
        ApplyList(response.Models, response.Message);
        return Task.CompletedTask;
      }

      protected override Task HandleError(SharedProblemDetails problem, CancellationToken cancellationToken)
      {
        ApplyList([], problem.Detail);
        return base.HandleError(problem, cancellationToken);
      }

      private void ApplyList(IReadOnlyList<string> models, string? message)
      {
        ChatTargetState.ListedEndpoint = ChatTargetFields.NormalizeEndpoint(ListedForEndpoint);
        ChatTargetState.ListedModels = models;
        ChatTargetState.ListMessage = message;
      }
    }
  }
}
