#region Purpose
// SetAccountLock action: persists the desired account lock state.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals;

using static SetAccountLock;

partial class PrincipalState
{
  public static class SetAccountLockActionSet
  {
    [TrackAction]
    public sealed class Action : IBaseAction
    {
      public Command Command { get; }

      public Action(Command command)
      {
        Command = command;
      }
    }

    internal class Handler : DefaultApiHandler<Action, Command, Response>
    {
      public Handler(
        IStore store,
        IWebServerApiService webServerApiService,
        ILogger<Handler> logger,
        IPublisher<ClientPipeline> publisher)
        : base(store, webServerApiService, logger, publisher)
      {
      }

      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken)
      {
        return Task.FromResult<Command?>(new Command
        {
          PrincipalId = action.Command.PrincipalId,
          IsLocked = action.Command.IsLocked
        });
      }

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        _ = response;
        _ = cancellationToken;
        return Task.CompletedTask;
      }
    }
  }
}
