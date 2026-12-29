#region Purpose
// Preview the directory and replace the displayed snapshot on success.
#endregion

namespace TimeWarp.Architecture.Features.Admin.DirectorySync;

using static TimeWarp.Architecture.Features.Admin.DirectorySync.PreviewDirectory;

partial class DirectoryState
{
  public static class PreviewDirectoryActionSet
  {
    [TrackAction]
    [CommandPaletteOptOut("Requires an administrator in the directory page.")]
    public sealed class Action : IBaseAction;

    internal sealed class Handler(IStore store, IWebServerApiService webServerApiService,
      ILogger<Handler> logger, IPublisher<ClientPipeline> publisher)
      : DefaultApiHandler<Action, Command, Response>(store, webServerApiService, logger, publisher)
    {
      protected override bool HandleRequestExceptions => true;

      protected override Task<Command?> GetRequest(Action action, CancellationToken cancellationToken) =>
        Task.FromResult<Command?>(new Command { Token = DirectoryState.DirectoryData!.Token });

      protected override Task HandleSuccess(Response response, CancellationToken cancellationToken)
      {
        DirectoryState.DirectoryData = response.DirectoryData;
        DirectoryState.Error = null;
        return Task.CompletedTask;
      }

      protected override async Task HandleError(SharedProblemDetails sharedProblemDetails, CancellationToken cancellationToken)
      {
        DirectoryState.DirectoryData = null;
        DirectoryState.Error = sharedProblemDetails.Title ?? "Could not load directory sync.";
        await base.HandleError(sharedProblemDetails, cancellationToken);
      }
    }
  }
}
