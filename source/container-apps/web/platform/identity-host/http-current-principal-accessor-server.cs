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
#endregion

namespace TimeWarp.Architecture.Services;

internal sealed class HttpCurrentPrincipalAccessor : ICurrentPrincipalAccessor
{
  private readonly IHttpContextAccessor HttpContextAccessor;

  public HttpCurrentPrincipalAccessor(IHttpContextAccessor httpContextAccessor)
  {
    HttpContextAccessor = httpContextAccessor;
  }

  public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken)
  {
    CurrentCaller? currentCaller = Resolve();
    return Task.FromResult(currentCaller?.SubjectPrincipalId);
  }

  public Task<CurrentCaller?> GetCurrentCallerAsync(CancellationToken cancellationToken) =>
    Task.FromResult(Resolve());

  private CurrentCaller? Resolve() =>
    RequestCallerResolver.Resolve(HttpContextAccessor.HttpContext?.User)?.CurrentCaller;
}
