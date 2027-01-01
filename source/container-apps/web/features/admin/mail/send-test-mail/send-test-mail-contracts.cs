#region Purpose
// Send a transactional mail test.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Mail;

[ApiEndpoint]
[EndpointAuthorize(Policy = PermissionIds.AdminAccess, AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken)]
public static partial class SendTestMail
{
  [ApiRoute("api/admin/mail/test", HttpVerb.Post)]
  [Operation("mail.test", Description = "Send a transactional mail test.", Group = "admin.mail")]
  public sealed partial class Command : IAuthApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Recipient email address.")]
    public string Recipient { get; set; } = null!;
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.Recipient).NotEmpty().EmailAddress();
    }
  }

  public sealed record Response(DateTimeOffset At, string Outcome);

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    _ => new Response(DateTimeOffset.UnixEpoch, "Accepted");
}
