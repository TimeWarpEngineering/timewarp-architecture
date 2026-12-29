#region Purpose
// Endpoint-centric contract for starting a WebAuthn passkey authentication ceremony.
#endregion

#region Design
// Empty body, same shape as StartPasskeyRegistration: the returned options carry an empty
// allowCredentials list (discoverable-credential-first — the platform's passkey UI lets the user
// pick, rather than the server pre-listing candidates, which would require knowing identity before
// authentication starts).
// No GetMockResponseFactory — see StartPasskeyRegistration's Design region.
// [EndpointAllowAnonymous] (task 110): issues a fresh challenge for a not-yet-authenticated
// browser — nothing to authorize yet.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

[ApiEndpoint]
[EndpointAllowAnonymous("Issues a fresh challenge for a not-yet-authenticated browser — nothing to authorize yet.")]
public static partial class StartPasskeyAuthentication
{
  [ApiRoute("api/identity/passkey/authenticate/options", HttpVerb.Post)]
  [Operation("passkey-authentication.start", Description = "Start passkey sign-in and return WebAuthn assertion options.", Group = "identity")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Command>;

  public sealed class Response
  {
    [Description("The WebAuthn options as JSON, ready for the browser.")]
    public string OptionsJson { get; }

    [Description("Original sign-in address for browsers without related origin support.")]
    public string? FallbackOrigin { get; init; }

    public Response(string optionsJson)
    {
      OptionsJson = Guard.Against.NullOrEmpty(optionsJson);
    }
  }
}
