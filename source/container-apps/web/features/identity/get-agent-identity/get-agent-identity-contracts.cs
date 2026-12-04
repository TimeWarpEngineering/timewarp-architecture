#region Purpose
// Endpoint-centric contract for an authenticated agent to read its own identity (principal id, kind,
// trust tier, and the scopes carried by the presented bearer token) — the bearer-token analog of
// GetCurrentSession.
#endregion

#region Design
// Route-only, empty body: identity comes from the request's Authorization: Bearer token (validated
// by the agent-token authentication scheme — features/identity/agent-token-authentication-scheme-server.cs),
// never from a client-supplied id. Protected by PermissionIds.IdentityRead under
// agent-token only — IPermissionEvaluator expands scope identity:read via AgentScopePermissionSeed.
// Proves end-to-end that bearer validation and scope→permission enforcement work.
// Scopes on the Response are the scopes carried by the CURRENT token (from its claims), not every
// scope the principal could ever hold — a principal with two registered keys, each token issued with
// different scopes, would report different Scopes here depending on which token is presented.
// No GetMockResponseFactory — see StartAgentKeyRegistration's Design region.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

[ApiEndpoint]
[EndpointAuthorize
(
  Policy = PermissionIds.IdentityRead,
  AuthenticationSchemes = AuthenticationSchemeNames.AgentToken
)]
public static partial class GetAgentIdentity
{
  [ApiRoute("api/identity/agent/me", HttpVerb.Get)]
  [Operation("agent-identity.get", Description = "Return the calling agent's principal, trust tier, and token scopes.", Group = "identity")]
  public sealed partial class Query : IApiRequest, IQuery<OneOf<Response, SharedProblemDetails>>;

  public sealed class Validator : AbstractValidator<Query>;

  public sealed class Response
  {
    [Description("The id of the principal.")]
    public PrincipalId PrincipalId { get; }
    [Description("The kind of principal.")]
    public PrincipalKind PrincipalKind { get; }
    [Description("The principal's trust tier.")]
    public TrustTier TrustTier { get; }
    [Description("The scopes carried by the presented bearer token.")]
    public IReadOnlyList<string> Scopes { get; }

    public Response(PrincipalId principalId, PrincipalKind principalKind, TrustTier trustTier, IReadOnlyList<string> scopes)
    {
      if (principalId.IsEmpty)
      {
        throw new ArgumentException("PrincipalId cannot be empty.", nameof(principalId));
      }

      PrincipalId = principalId;
      PrincipalKind = principalKind;
      TrustTier = trustTier;
      Scopes = Guard.Against.Null(scopes);
    }
  }
}
