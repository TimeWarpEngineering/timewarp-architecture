#region Purpose
// Dispatch ListJobs from the jobs page.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Jobs;

using static TimeWarp.Architecture.Features.Admin.Jobs.ListJobs;

partial class JobsState
{
  internal static class ListJobsActionSet
  {
    [CommandPaletteOptOut("Requires the jobs page selection.")]
    [TrackAction]
    internal sealed class Action : IBaseAction
    {
      public Action(string status, int offset)
      {
        Status = status;
        Offset = offset;
      }

      public string Status { get; }
      public int Offset { get; }
    }

    internal sealed class Handler(IStore store, IWebServerApiService webServerApiService,
      ILogger<Handler> logger, IPublisher<ClientPipeline> publisher)
      : DefaultApiHandler<Action, Query, Response>(store, webServerApiService, logger, publisher)
    {
      protected override bool HandleRequestExceptions => true;

      protected override Task<Query?> GetRequest(Action action, CancellationToken cancellationToken) =>
        Task.FromResult<Query?>(new Query { Status = action.Status, Offset = action.Offset });

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        JobsState.SnapshotResponse = response;
        JobsState.Error = null;
        return Task.CompletedTask;
      }

      protected override async Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken)
      {
        JobsState.SnapshotResponse = null;
        JobsState.Error = "Could not load jobs and schedules.";
        await base.HandleError(sharedProblemDetails, cancellationToken);
      }
    }
  }
}
