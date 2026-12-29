#region Purpose
// Read directory synchronization through the session-bound host service.
#endregion

namespace TimeWarp.Architecture.Features.Admin.DirectorySync.Application;

using static TimeWarp.Architecture.Features.Admin.DirectorySync.ReadDirectory;

public sealed partial class ReadDirectory
{
  public class Handler(IDirectoryOperations directoryOperations) : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Query query, CancellationToken cancellationToken)
    {
      OneOf<MicrosoftAdministration.DirectoryData, SharedProblemDetails> result = await directoryOperations.ReadAsync(cancellationToken).ConfigureAwait(false);
      return result.IsT0 ? new Response(result.AsT0) : result.AsT1;
    }
  }
}
