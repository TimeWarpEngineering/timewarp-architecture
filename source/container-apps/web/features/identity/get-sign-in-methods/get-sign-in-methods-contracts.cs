#region Purpose
// Public list of sign-in methods the browser should render right now.
#endregion

#region Design
// Anonymous on purpose — the login page has no session. Response is the offered method list
// in enum order plus PasskeyAudience, so the login page can hide create-account and, under
// AdministratorsOnly, move passkey sign-in behind a small administrator link, without offering a
// button that returns 403. The audience is not a secret: it only says who may use a passkey. Do
// not leak TenantId, EntraAllowBootstrap, or
// PasskeyPromptMode. Passkey is always offered; PasskeyAudience says who may use it. Microsoft365
// is offered when it is wired (Authentication:Entra:ClientId) AND site settings EntraSignInEnabled
// is on, so the button never 404s and never
// shows when administrators disabled sign-in at runtime. A missing site-settings row reports
// Anyone, the same default as a fresh row.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

[ApiEndpoint]
[EndpointAllowAnonymous("Login page needs a public read of the offered sign-in methods; the payload is that list.")]
public static partial class GetSignInMethods
{
  [ApiRoute("api/identity/sign-in-methods", HttpVerb.Get)]
  [Operation("sign-in-methods.list", Description = "List the sign-in methods the login page should offer.", Group = "identity")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>;

  public sealed class Response
  {
    [Description("The sign-in methods currently offered.")]
    public IReadOnlyList<SignInMethod> Methods { get; }

    [Description("Who may hold and use a passkey on this site.")]
    public PasskeyAudience PasskeyAudience { get; }

    [Description("Whether the home directory is available for manual sync.")]
    public bool DirectorySyncAvailable { get; }

    public Response(IReadOnlyList<SignInMethod> methods, PasskeyAudience passkeyAudience = PasskeyAudience.Anyone, bool directorySyncAvailable = false)
    {
      Methods = methods;
      PasskeyAudience = passkeyAudience;
      DirectorySyncAvailable = directorySyncAvailable;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    _ => new Response([SignInMethod.Passkey]);
}
