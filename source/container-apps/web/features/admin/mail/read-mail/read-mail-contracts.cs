#region Purpose
// Inspect mail delivery settings.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Mail;

[ApiEndpoint]
[EndpointAuthorize(Policy = PermissionIds.AdminAccess, AuthenticationSchemes = AuthenticationSchemeNames.SessionOrAgentToken)]
public static partial class ReadMail
{
  [ApiRoute("api/admin/mail", HttpVerb.Get)]
  [Operation("mail.read", Description = "Inspect mail delivery settings.", Group = "admin.mail")]
  public sealed partial class Query : IAuthApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>;

  public sealed record Response(string Sender, bool FromSet, bool Development, string Delivery, bool Fenced,
    int Domains, int Addresses, bool Durable, SendTestMail.Response? LastResponse);

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    _ => new Response("Development", false, true, "Default", true, 0, 0, false, null);
}
