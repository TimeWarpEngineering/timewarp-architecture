#region Purpose
// Bridge the application handlers to the browser session and directory infrastructure in the web host.
#endregion

namespace TimeWarp.Architecture.Features.Admin.DirectorySync.Application;

public interface IDirectoryOperations
{
  Task<OneOf<MicrosoftAdministration.DirectoryData, SharedProblemDetails>> ReadAsync(CancellationToken cancellationToken);
  Task<OneOf<MicrosoftAdministration.DirectoryData, SharedProblemDetails>> PreviewAsync(string token, CancellationToken cancellationToken);
  Task<OneOf<MicrosoftAdministration.DirectoryData, SharedProblemDetails>> ApplyAsync(string token, string revision, Guid[] selected, CancellationToken cancellationToken);
}
