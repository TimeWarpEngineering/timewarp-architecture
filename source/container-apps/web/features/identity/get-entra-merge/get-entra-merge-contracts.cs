#region Purpose
// Read the current browser session's pending Microsoft 365 merge without consuming it.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

[ApiEndpoint]
[EndpointAuthorize(Policy = PermissionIds.CredentialManageSelf, AuthenticationSchemes = AuthenticationSchemeNames.IdentitySession)]
public static partial class GetEntraMerge
{
  [ApiRoute("api/identity/entra/merge", HttpVerb.Get)]
  [Operation("entra-link.get-merge", Description = "Check the current session's pending Microsoft 365 merge.", Group = "identity")]
  public sealed partial class Query : IAuthApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>;

  public sealed record Response(string? Proof, string? Account, string? Organization, string? KeptAccount, EntraAcceptedTenant? EntraAcceptedTenant = null);
}
