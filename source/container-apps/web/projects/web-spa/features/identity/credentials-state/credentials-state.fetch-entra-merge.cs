#region Purpose
// Load a fresh merge preview for Settings. Only the explicit form POST can consume the proof.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

partial class CredentialsState
{
  public static class FetchEntraMergeActionSet
  {
    [CommandPaletteOptOut("Settings reads the pending confirmation on navigation.")]
    public sealed class Action : IBaseAction;

    internal sealed class Handler(IStore store, IWebServerApiService webServerApiService) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        CredentialsState.PendingMergeResponse = null;
        OneOf<GetEntraMerge.Response, FileResponse, SharedProblemDetails> result =
          await webServerApiService.GetResponse<GetEntraMerge.Response>(new GetEntraMerge.Query(), cancellationToken);
        CredentialsState.PendingMergeResponse = result.IsT0 ? result.AsT0 : new GetEntraMerge.Response(null, null, null, null);
      }
    }
  }
}
