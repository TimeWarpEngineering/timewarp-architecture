#region Purpose
// SetUserChatTarget: sends a new personal endpoint, model, and key, and stores only the returned status.
#endregion

#region Design
// The action holds the endpoint, model, and key for the request. HandleSuccess does not copy the
// key into state. The palette is opted out so the secret is not a command argument.
// The page clears the key only on ApiOutcome.Succeeded. SaveFailed gates the chat readiness refresh.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

using static SetUserChatTarget;

partial class UserChatTargetState
{
  public static class SetUserChatTargetActionSet
  {
    [TrackAction]
    [CommandPaletteOptOut("Writes a secret from Profile. The palette must not take the key.")]
    public sealed class Action : IBaseAction
    {
      public Action(string endpoint, string model, string apiKey)
      {
        Endpoint = endpoint;
        Model = model;
        ApiKey = apiKey;
      }

      public string Endpoint { get; }

      public string Model { get; }

      public string ApiKey { get; }
    }

    internal sealed class Handler : DefaultApiHandler<Action, Command, Response>
    {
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
        return Task.FromResult<Command?>(new Command { Endpoint = action.Endpoint, Model = action.Model, ApiKey = action.ApiKey });
      }

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        UserChatTargetState.Apply(response);
        await Publisher.Publish(
          new OutcomeNotification(MessageBarIntent.Success, "Chat target saved."),
          cancellationToken);
      }

      protected override Task HandleError(SharedProblemDetails problem, CancellationToken cancellationToken)
      {
        UserChatTargetState.SaveFailed = true;
        return base.HandleError(problem, cancellationToken);
      }
    }
  }
}
