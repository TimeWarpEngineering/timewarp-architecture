#region Purpose
// Cookie-free IAgentCallerContext implementation: reads the agent-token scheme's claims off the
// current HttpContext.User, populated earlier by AgentTokenAuthenticationHandler.
#endregion

#region Design
// Scoped (per-request IHttpContextAccessor). AuthenticationType is checked defensively even though
// IdentityReadPolicy restricts AuthenticationSchemes to ONLY "agent-token".
// Claim type constants come from api AgentTokenDefaults (PrincipalIdClaimType matches web's
// IdentitySessionDefaults.PrincipalIdClaimType).
// Internal: Program registers it against IAgentCallerContext. No other assembly names the class.
#endregion

namespace TimeWarp.Architecture.Services;

internal sealed class AgentCallerContext : IAgentCallerContext
{
  private readonly IHttpContextAccessor HttpContextAccessor;

  public AgentCallerContext(IHttpContextAccessor httpContextAccessor)
  {
    HttpContextAccessor = httpContextAccessor;
  }

  public AgentCaller? GetCurrentCaller()
  {
    ClaimsPrincipal? userClaimsPrincipal = HttpContextAccessor.HttpContext?.User;
    if (userClaimsPrincipal?.Identity is not { IsAuthenticated: true } identity
      || !string.Equals(identity.AuthenticationType, AgentTokenDefaults.Scheme, StringComparison.Ordinal))
    {
      return null;
    }

    string? principalIdClaim = userClaimsPrincipal.FindFirstValue(AgentTokenDefaults.PrincipalIdClaimType);
    if (!Guid.TryParse(principalIdClaim, out Guid guid) || guid == Guid.Empty)
    {
      return null;
    }

    var scopes = userClaimsPrincipal.FindAll(AgentTokenDefaults.ScopeClaimType).Select(claim => claim.Value).ToList();
    var principalId = PrincipalId.From(guid);
    return new AgentCaller(principalId, principalId, scopes);
  }
}
