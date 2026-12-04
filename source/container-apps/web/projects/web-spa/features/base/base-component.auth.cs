#region Purpose
// BaseComponent partial: imperative authentication/authorization checks for component logic.
#endregion

#region Design
// Complements declarative AuthorizeView for decisions that live in code rather than markup —
// e.g. whether to dispatch an action or compute a value — without duplicating the check pattern
// in every component.
// A null policy means "authenticated at all", so callers are not forced to invent a policy for
// the common signed-in/anonymous branch.
// CheckAuthorization: Re-read on every check. Callers do not render a cached AuthenticationState.
#endregion

namespace TimeWarp.Architecture.Features;

partial class BaseComponent
{
  [Inject] protected IAuthorizationService AuthorizationService { get; set; } = null!;
  [Inject] protected AuthenticationStateProvider AuthenticationStateProvider { get; set; } = null!;

  protected async Task<bool> CheckAuthorization(string? policy = null)
  {
#pragma warning disable BL0013
    AuthenticationState authenticationState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013
    ClaimsPrincipal userClaimsPrincipal = authenticationState.User;

    if (policy is null)
    {
      return userClaimsPrincipal.Identity?.IsAuthenticated ?? false;
    }

    AuthorizationResult authAuthorizationResult = await AuthorizationService.AuthorizeAsync(userClaimsPrincipal, policy);
    return authAuthorizationResult.Succeeded;
  }
}
