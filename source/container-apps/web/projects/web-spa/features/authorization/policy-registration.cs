#region Purpose
// Composition root for all client-side authorization policies.
#endregion

#region Design
// Anonymous = always true; Authenticated = any signed-in principal (not permission-mapped).
// Permission-backed page/nav policies (task 182-003): policy name == PermissionIds.
// Pure WASM SPA: AddPermissionClaimPolicies (RequireClaim from session-projected claims —
// no evaluator in the browser). Web.Server composes this same ConfigureServices for
// prerender AFTER AddPermissionPolicies — overwriting would replace PermissionRequirement
// with RequireClaim and break server admin APIs (evaluator path). Skip claim policies when
// a permission id is already registered (server PermissionRequirement wins; prerender
// AuthorizeView then uses the evaluator against the cookie principal, which is correct).
// AddPolicies: Pure WASM: register claim policies. Hosted under web-server (prerender): keep
// server's PermissionRequirement policies — do not overwrite with RequireClaim.
#endregion

namespace TimeWarp.Architecture;

using static AuthorizationConstants.Policies;

internal static class PolicyRegistration
{
  public static void AddPolicies(AuthorizationOptions authorizationOptions)
  {
    authorizationOptions.AddPolicy(
      Anonymous,
      authorizationPolicyBuilder => authorizationPolicyBuilder.RequireAssertion(static _ => true));

    authorizationOptions.AddPolicy(
      Authenticated,
      authorizationPolicyBuilder => authorizationPolicyBuilder.RequireAuthenticatedUser());

    if (authorizationOptions.GetPolicy(PermissionIds.AdminAccess) is null)
    {
      PermissionPolicyRegistration.AddPermissionClaimPolicies(authorizationOptions);
    }
  }
}
