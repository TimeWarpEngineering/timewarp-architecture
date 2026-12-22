#region Purpose
// Completes Microsoft 365 bootstrap by asserting an existing passkey and attaching parked Entra claims.
#endregion

#region Design
// Anonymous: this is the sign-in that also attaches Entra. UserHandle unused (same as
// CompletePasskeyAuthentication). Park id is the HttpOnly cookie, not the body.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

[ApiEndpoint]
[EndpointAllowAnonymous("Completes parked Entra bootstrap by proving an existing passkey; no session exists until this succeeds.")]
public static partial class CompleteEntraBootstrapExisting
{
  [ApiRoute("api/identity/entra/choice/existing", HttpVerb.Post)]
  [Operation("entra-bootstrap.complete-existing", Description = "Prove an existing passkey and link the parked Microsoft 365 sign-in to it.", Group = "identity")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("The credential id, base64url, as returned by the browser.")]
    public string CredentialId { get; set; } = null!;
    [Description("The base64url clientDataJSON from the browser's WebAuthn response.")]
    public string ClientDataJson { get; set; } = null!;
    [Description("The base64url authenticatorData from the browser's WebAuthn assertion.")]
    public string AuthenticatorData { get; set; } = null!;
    [Description("The base64url assertion signature from the browser.")]
    public string Signature { get; set; } = null!;
    [Description("The base64url user handle from the assertion, or null; not used for lookup.")]
    public string? UserHandle { get; set; }
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.CredentialId).NotEmpty().MaximumLength(2 * 1024);
      RuleFor(command => command.ClientDataJson).NotEmpty().MaximumLength(64 * 1024);
      RuleFor(command => command.AuthenticatorData).NotEmpty().MaximumLength(64 * 1024);
      RuleFor(command => command.Signature).NotEmpty().MaximumLength(64 * 1024);
      RuleFor(command => command.UserHandle).MaximumLength(2 * 1024);
    }
  }

  public sealed class Response
  {
    [Description("The id of the principal the Microsoft 365 sign-in was linked to.")]
    public PrincipalId PrincipalId { get; }
    [Description("The path the browser should navigate to next.")]
    public string Destination { get; }

    public Response(PrincipalId principalId, string destination)
    {
      if (principalId.IsEmpty)
      {
        throw new ArgumentException("PrincipalId cannot be empty.", nameof(principalId));
      }

      PrincipalId = principalId;
      Destination = Guard.Against.Null(destination);
    }
  }
}
