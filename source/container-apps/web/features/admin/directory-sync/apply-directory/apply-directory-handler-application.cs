#region Purpose
// Apply directory synchronization through the session-bound host service.
#endregion

namespace TimeWarp.Architecture.Features.Admin.DirectorySync.Application;

using static TimeWarp.Architecture.Features.Admin.DirectorySync.ApplyDirectory;

public sealed partial class ApplyDirectory
{
  public class Handler(IDirectoryOperations directoryOperations) : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Command command, CancellationToken cancellationToken)
    {
      OneOf<MicrosoftAdministration.DirectoryData, SharedProblemDetails> result = await directoryOperations.ApplyAsync(command.Token, command.Revision, command.Selected, cancellationToken).ConfigureAwait(false);
      return result.IsT0 ? new Response(result.AsT0) : result.AsT1;
    }
  }
}
