#region Purpose
// Record that one authentication setup-checklist item is the state the administrator wants.
#endregion

#region Design
// SettingsWrite, same gate as UpdateSiteSettings. The item id is the route. A retry marks the
// same id, so the command is IIdempotentCommand. An unknown id, or one whose condition is false,
// gets 400 (NotOnChecklist) and leaves the row unchanged. The response is the checklist still
// showing, plus the new concurrency token, so the open authentication form can keep its version.
// Who marked the item is not stored.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession + "," + AuthenticationSchemeNames.MockIdentitySession
)]
public static partial class MarkAuthenticationSetupIntended
{
  [ApiRoute("api/settings/authentication-setup/{ItemId}/intended", HttpVerb.Put)]
  [Operation
  (
    "authentication-setup.mark-intended",
    Description = "Mark one authentication setup item as intended.",
    Group = "settings"
  )]
  public sealed partial class Command
    : IApiRequest, IIdempotentCommand<OneOf<Response, SharedProblemDetails>>
  {
    public Command()
    {
      ItemId = null!;
    }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.ItemId).NotEmpty();
    }
  }

  public sealed class Response
  {
    /// <summary>Concurrency token after the mark.</summary>
    public long Version { get; }

    /// <summary>Checklist rows still showing after the mark.</summary>
    public List<AuthenticationSetupChecklistItem> SetupChecklist { get; }

    public Response(long version, List<AuthenticationSetupChecklistItem>? setupChecklist = null)
    {
      Version = version;
      SetupChecklist = setupChecklist is null ? [] : [.. setupChecklist];
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(version: 1);
  }
}
