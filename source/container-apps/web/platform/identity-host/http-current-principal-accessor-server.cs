#region Purpose
// Scheme-agnostic ICurrentPrincipalAccessor implementation: resolves the caller (subject and
// actor) from the identities the authorization middleware attached to HttpContext.User.
#endregion

#region Design
// Scoped (per-request IHttpContextAccessor), matching CookieBrowserSessionService/AgentCallerContext.
// Does NOT call HttpContext.AuthenticateAsync for one scheme (unlike CookieBrowserSessionService)
// and does NOT check AuthenticationType against one expected scheme (unlike AgentCallerContext):
// on a dual-scheme route HttpContext.User already carries one ClaimsIdentity per scheme that
// succeeded. RequestCallerResolver reads them (task 409): it returns a caller only when every
// identity agrees, so a delegated bearer next to another principal's cookie resolves to null.
// GetCurrentPrincipalIdAsync is the subject (whose data); GetCurrentCallerAsync adds the actor.
// Null-safe throughout (no exceptions): no HttpContext, no authenticated identity, a missing or
// unparsable claim, or disagreeing identities all return null rather than throwing.
// Anonymous routes (task 409 review M2). [AllowAnonymous] endpoints list no schemes, so only the
// default identity-session scheme ran and a bearer is never read. GetProfile is such a route:
// anonymous callers get the demo profile. When the request has no authenticated identity, the
// endpoint allows anonymous, and an Authorization header is present, the accessor authenticates
// the agent-token scheme itself and accepts the result only when it is a delegated caller. An
// ordinary agent token keeps the anonymous behaviour (it has no profile of its own to read), and
// a failed or revoked token is anonymous too, which on these routes is public demo data. A
// cookie, when present, already authenticated, so this path never mixes identities. The handler
// still checks the grant (GetProfile asks CallerPermissionCheck for profile.read).
// AuthenticateAsync is cached per scheme for the request, so calling twice costs one validation.
#endregion

namespace TimeWarp.Architecture.Services;

internal sealed class HttpCurrentPrincipalAccessor : ICurrentPrincipalAccessor
{
  private readonly IHttpContextAccessor HttpContextAccessor;

  public HttpCurrentPrincipalAccessor(IHttpContextAccessor httpContextAccessor)
  {
    HttpContextAccessor = httpContextAccessor;
  }

  public async Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken)
  {
    CurrentCaller? currentCaller = await ResolveAsync().ConfigureAwait(false);
    return currentCaller?.SubjectPrincipalId;
  }

  public Task<CurrentCaller?> GetCurrentCallerAsync(CancellationToken cancellationToken) =>
    ResolveAsync();

  private async Task<CurrentCaller?> ResolveAsync()
  {
    HttpContext? httpContext = HttpContextAccessor.HttpContext;
    if (httpContext is null)
    {
      return null;
    }

    if (!IsAnonymousRouteWithBearer(httpContext))
    {
      return RequestCallerResolver.Resolve(httpContext.User)?.CurrentCaller;
    }

    AuthenticateResult authenticateResult =
      await httpContext.AuthenticateAsync(AgentTokenDefaults.Scheme).ConfigureAwait(false);
    if (!authenticateResult.Succeeded)
    {
      return null;
    }

    CurrentCaller? currentCaller = RequestCallerResolver.Resolve(authenticateResult.Principal)?.CurrentCaller;
    return currentCaller is { IsDelegated: true } ? currentCaller : null;
  }

  private static bool IsAnonymousRouteWithBearer(HttpContext httpContext) =>
    !httpContext.User.Identities.Any(static claimsIdentity => claimsIdentity.IsAuthenticated)
    && httpContext.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null
    && !string.IsNullOrWhiteSpace(httpContext.Request.Headers.Authorization);
}
