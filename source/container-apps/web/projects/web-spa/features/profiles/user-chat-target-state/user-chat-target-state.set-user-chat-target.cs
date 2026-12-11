#region Purpose
// SetUserChatTarget: sends a new personal key and stores only the returned status.
#endregion

#region Design
// The action holds the key for the request. HandleSuccess does not copy it into state. The
// palette is opted out so the secret is not a command argument. SaveFailed keeps the page from
// clearing the masked input after a problem.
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
      public Action(string apiKey)
      {
        ApiKey = apiKey;
      }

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
        return Task.FromResult<Command?>(new Command { ApiKey = action.ApiKey });
      }

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        UserChatTargetState.Apply(response);
        await Publisher.Publish(
          new OutcomeNotification(MessageBarIntent.Success, "xAI API key saved."),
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
