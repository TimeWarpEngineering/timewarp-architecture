#region Purpose
// Cookie-free IAgentCallerContext implementation: reads the agent-token scheme's claims off the
// current HttpContext.User, populated earlier in the pipeline by AgentTokenAuthenticationHandler.
#endregion

#region Design
// Scoped (per-request IHttpContextAccessor), matching CookieBrowserSessionService's lifetime.
// AuthenticationType is checked defensively (not merely IsAuthenticated) even though structural
// scheme isolation already guarantees this: get-agent-identity-endpoint.cs's
// Agent-only contracts restrict AuthenticationSchemes to agent-token (e.g. GetAgentIdentity), so
// ASP.NET Core's authorization middleware never asks the cookie scheme to authenticate for those
// endpoints and reassigns HttpContext.User to the agent-token principal on success — the
// AuthenticationType check costs one property read and protects against a future endpoint reusing
// this context without the same scheme restriction. Also used by PermissionEvaluator.
// Task 409: actor and subject come from RequestCallerResolver, so a request whose identities
// disagree (a delegated bearer beside another principal's cookie) has no agent caller.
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

    ResolvedRequestCaller? resolvedRequestCaller = RequestCallerResolver.Resolve(userClaimsPrincipal);
    if (resolvedRequestCaller is null
      || !string.Equals(resolvedRequestCaller.AuthenticationScheme, AgentTokenDefaults.Scheme, StringComparison.Ordinal))
    {
      return null;
    }

    List<string> scopes = identity is ClaimsIdentity claimsIdentity
      ? [.. claimsIdentity.FindAll(AgentTokenDefaults.ScopeClaimType).Select(claim => claim.Value)]
      : [];
    CurrentCaller currentCaller = resolvedRequestCaller.CurrentCaller;
    return new AgentCaller(currentCaller.ActorPrincipalId, currentCaller.SubjectPrincipalId, scopes);
  }
}
