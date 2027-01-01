#region Purpose
// Dispatch ManageJob from the jobs page.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Jobs;

using static TimeWarp.Architecture.Features.Admin.Jobs.ManageJob;

partial class JobsState
{
  internal static class ManageJobActionSet
  {
    [CommandPaletteOptOut("Requires the jobs page selection.")]
    [TrackAction]
    internal sealed class Action : IBaseAction
    {
      public Action(Guid key, JobOperation jobOperation)
      {
        Key = key;
        JobOperation = jobOperation;
      }

      public Guid Key { get; }
      public JobOperation JobOperation { get; }
    }

    internal sealed class Handler(IStore store, IWebServerApiService webServerApiService,
      ILogger<Handler> logger, IPublisher<ClientPipeline> publisher)
      : DefaultApiHandler<Action, Command, Response>(store, webServerApiService, logger, publisher)
    {
      protected override bool HandleRequestExceptions => true;

      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken) =>
        Task.FromResult<Command?>(new Command { Key = action.Key, JobOperation = action.JobOperation });

      protected override async Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        await Publisher.Publish(new OutcomeNotification(
          response.Changed ? MessageBarIntent.Success : MessageBarIntent.Warning,
          response.Changed ? "Update applied." : response.JobOperation == JobOperation.Retry
            ? "Retry unavailable. The job is no longer dead or another active job holds the same singleton key."
            : "The row has changed. Review the refreshed list."), cancellationToken);
      }
    }
  }
}
