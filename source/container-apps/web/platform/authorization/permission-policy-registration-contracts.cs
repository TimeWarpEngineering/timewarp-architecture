#region Purpose
// Registration helpers: each PermissionIds entry becomes an ASP.NET policy (server + SPA).
#endregion

#region Design
// Task 182-001/002/003: one registry (PermissionIds) + dual registration methods:
//   AddPermissionPolicies      — server: PermissionRequirement → IPermissionEvaluator
//   AddPermissionClaimPolicies — SPA: RequireClaim(PermissionIds.ClaimType, id) from session-
//                                projected claims (WASM has no grant store / evaluator)
// Policy name is identity with the permission id (1:1). Scheme lists stay on
// [EndpointAuthorize(AuthenticationSchemes)] for FastEndpoints (task 158); SPA has no scheme
// restriction on policies. Contracts layer holds both helpers so web-server and web-spa share
// one call site; Microsoft.AspNetCore.Authorization is the only host package contracts needs.
// Platform cluster: registration is host wiring; PermissionIds stay Features substrate.
#endregion

namespace TimeWarp.Architecture.Authorization;

using Microsoft.AspNetCore.Authorization;
using TimeWarp.Architecture.Features;

[Description("Permission-backed ASP.NET policy registration (policy name == PermissionIds).")]
public static class PermissionPolicyRegistration
{
  [Description("Every permission id is a policy name (1:1 disposition).")]
  public static IReadOnlyList<string> AllPermissionPolicyNames => PermissionIds.All;

  public static void AddPermissionPolicies(AuthorizationOptions options)
  {
    ArgumentNullException.ThrowIfNull(options);

    foreach (string permissionId in PermissionIds.All)
    {
      options.AddPolicy(
        permissionId,
        policy => policy.AddRequirements(new PermissionRequirement(permissionId)));
    }
  }

  public static void AddPermissionClaimPolicies(AuthorizationOptions options)
  {
    ArgumentNullException.ThrowIfNull(options);

    foreach (string permissionId in PermissionIds.All)
    {
      options.AddPolicy(
        permissionId,
        policy => policy.RequireClaim(PermissionIds.ClaimType, permissionId));
    }
  }
}
