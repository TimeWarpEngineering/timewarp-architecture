#region Purpose
// Preview directory synchronization in an administrator browser session.
#endregion

namespace TimeWarp.Architecture.Features.Admin.DirectorySync;

[ApiEndpoint]
[EndpointAuthorize(Policy = PermissionIds.SettingsWrite, AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession)]
public static partial class PreviewDirectory
{
  [ApiRoute("api/admin/directory-sync/preview", HttpVerb.Post)]
  [Operation("directory-sync.preview", Description = "Preview directory synchronization.", Group = "admin.directory-sync")]
  public sealed partial class Command : IAuthApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Browser antiforgery token.")]
    public string Token { get; set; } = null!;
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.Token).NotEmpty();
    }
  }

  public sealed record Response(MicrosoftAdministration.DirectoryData DirectoryData);

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    _ => new Response(new("mock", new Uri("https://portal.azure.com/"), "Directory sync is offline.", null, false, null, []));
}
