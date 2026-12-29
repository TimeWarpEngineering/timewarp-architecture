#region Purpose
// Apply directory synchronization in an administrator browser session.
#endregion

namespace TimeWarp.Architecture.Features.Admin.DirectorySync;

[ApiEndpoint]
[EndpointAuthorize(Policy = PermissionIds.SettingsWrite, AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession)]
public static partial class ApplyDirectory
{
  [ApiRoute("api/admin/directory-sync/apply", HttpVerb.Post)]
  [Operation("directory-sync.apply", Description = "Apply directory synchronization.", Group = "admin.directory-sync")]
  public sealed partial class Command : IAuthApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Browser antiforgery token.")]
    public string Token { get; set; } = null!;
    [Description("Opaque preview key.")]
    public string Revision { get; set; } = null!;
    [Description("People selected for this run.")]
    public Guid[] Selected { get; set; } = [];
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.Token).NotEmpty();
      RuleFor(command => command.Revision).NotEmpty();
      RuleFor(command => command.Selected).NotNull();
    }
  }

  public sealed record Response(MicrosoftAdministration.DirectoryData DirectoryData);

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    _ => new Response(new("mock", new Uri("https://portal.azure.com/"), "Directory sync is offline.", null, false, null, []));
}
