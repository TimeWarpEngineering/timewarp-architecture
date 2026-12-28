#region Purpose
// Set a principal's desired lock state without accepting an actor from the client.
#endregion

#region Design
// A retry sets the same state without adding another history entry.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Principals;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.AdminPrincipalsManage,
  AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken
)]
public static partial class SetAccountLock
{
  [ApiRoute("api/admin/principals/{PrincipalId:PrincipalId}/lock", HttpVerb.Put)]
  [Operation
  (
    "principals.set-lock",
    Description = "Lock or unlock an account.",
    Details = "Lock to block access or unlock to restore access without changing roles or credentials.",
    Group = "admin.principals"
  )]
  public sealed partial class Command : IAuthApiRequest, IIdempotentCommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("True to lock, false to unlock.")]
    public bool? IsLocked { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.PrincipalId).NotEmpty();
      RuleFor(command => command.IsLocked).NotNull();
    }
  }

  public sealed class Response(bool isLocked)
  {
    [Description("Whether the account is locked.")]
    public bool IsLocked { get; } = isLocked;
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    apiRequest => new Response(apiRequest is Command { IsLocked: true });
}
