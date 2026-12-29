#region Purpose
// Read directory synchronization in an administrator browser session.
#endregion

namespace TimeWarp.Architecture.Features.Admin.DirectorySync;

[ApiEndpoint]
[EndpointAuthorize(Policy = PermissionIds.SettingsWrite, AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession)]
public static partial class ReadDirectory
{
  [ApiRoute("api/admin/directory-sync", HttpVerb.Get)]
  [Operation("directory-sync.read", Description = "Read directory synchronization.", Group = "admin.directory-sync")]
  public sealed partial class Query : IAuthApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>;

  public sealed record Response(MicrosoftAdministration.DirectoryData DirectoryData);

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    _ => new Response(new("mock", new Uri("https://portal.azure.com/"), "Directory sync is offline.", null, false, null, []));
}
