#region Purpose
// Record that one authentication setup-checklist item is the state the administrator wants.
#endregion

#region Design
// SettingsWrite, same gate as UpdateSiteSettings. The item id is the route. A retry marks the
// same id, so the command is IIdempotentCommand. An unknown id, or one whose condition is false,
// gets 400 (NotOnChecklist) and leaves the row unchanged. A row that is not dismissable gets 400
// (NotDismissable) and is not stored. The response is the checklist still showing, plus the new
// concurrency token, so an open authentication form can keep its version. The Admin → Setup page
// dispatches it (task 615).
// Who marked the item is not stored.
// Task 635: assistant-no-chat-target is the one id whose mark changes a setting instead of
// storing the id: it turns the assistant off. AssistantEnabled is on the response so the SPA
// snapshot follows. A retry after that mark took effect finds the row gone and answers 400
// NotOnChecklist; the assistant stays off, so the retry changes nothing.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.SettingsWrite,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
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
    [Description("Concurrency token after the mark.")]
    public long Version { get; }

    [Description("Checklist rows still showing after the mark.")]
    public List<AuthenticationSetupChecklistItem> SetupChecklist { get; }

    [Description("Whether the in-app assistant is on after the mark. Marking assistant-no-chat-target intended turns it off.")]
    public bool AssistantEnabled { get; }

    public Response(long version, List<AuthenticationSetupChecklistItem>? setupChecklist = null, bool assistantEnabled = true)
    {
      Version = version;
      SetupChecklist = setupChecklist is null ? [] : [.. setupChecklist];
      AssistantEnabled = assistantEnabled;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory()
  {
    return _ => new Response(version: 1);
  }
}
