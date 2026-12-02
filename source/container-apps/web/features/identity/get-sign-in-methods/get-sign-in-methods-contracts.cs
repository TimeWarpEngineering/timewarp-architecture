#region Purpose
// Public list of sign-in methods the browser should render right now.
#endregion

#region Design
// Anonymous on purpose — the login page has no session. Response is the offered method list
// in enum order plus AllowNewPasskeyAccounts, so the login page can hide create-account
// without offering a button that returns 403. Do not leak TenantId, AllowBootstrap, or
// PasskeyPromptMode. Passkey is offered when it is listed. Microsoft365 is offered when it
// is listed AND site settings EntraSignInEnabled is on, so the button never 404s and never
// shows when administrators disabled sign-in at runtime. A missing site-settings row reports
// the flag as true, the same default as a fresh row.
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
    /// <summary>The sign-in methods currently offered.</summary>
    public IReadOnlyList<SignInMethod> Methods { get; }

    /// <summary>Whether the login page should offer creating a new account with a passkey.</summary>
    public bool AllowNewPasskeyAccounts { get; }

    public Response(IReadOnlyList<SignInMethod> methods, bool allowNewPasskeyAccounts = true)
    {
      Methods = methods;
      AllowNewPasskeyAccounts = allowNewPasskeyAccounts;
    }
  }

  public static MockResponseFactory<Response> GetMockResponseFactory() =>
    _ => new Response([SignInMethod.Passkey]);
}
