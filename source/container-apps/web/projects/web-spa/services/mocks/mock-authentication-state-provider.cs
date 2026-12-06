#region Purpose
// AuthenticationStateProvider stand-in that reports a fixed signed-in admin user.
#endregion

#region Design
// Registered only via MockAuthenticationRegistration (Development/Testing + Authentication:UseMock).
// Role claims carry RoleIds (GUID strings) for diagnostics/developer Claims page display; permission claims
// (PermissionIds.ClaimType) feed SPA AddPermissionClaimPolicies (task 182-003). Catalog All is
// projected so mock SystemAdmin exercises every gated surface offline. The "oid" claim mirrors
// historical Entra claim shapes. PrincipalIdClaimType carries MockUserIds.SystemAdminPrincipalId so pages
// that read the identity-session principal id (Agent links) work while UseMock is on.
// MockUserIds live under Features.Identity (task 104-021).
#endregion

namespace TimeWarp.Architecture.Services;

public partial class MockAuthenticationStateProvider : AuthenticationStateProvider
{
  public override Task<AuthenticationState> GetAuthenticationStateAsync()
  {
    List<Claim> claims =
    [
      new("oid", MockUserIds.SystemAdminPrincipalId.ToString()),
      new(ClaimTypes.NameIdentifier, MockUserIds.SystemAdminPrincipalId.ToString()),
      new(IdentitySessionAuthenticationStateProvider.PrincipalIdClaimType, MockUserIds.SystemAdminPrincipalId.ToString()),
      new(ClaimTypes.Name, "Mock User"),
      new(ClaimTypes.Role, RoleIds.MemberRoleId.ToString()),
      new(ClaimTypes.Role, RoleIds.AdministratorRoleId.ToString()),
      new(ClaimTypes.Role, RoleIds.DeveloperRoleId.ToString()),
    ];

    foreach (string permissionId in PermissionIds.All)
    {
      claims.Add(new Claim(PermissionIds.ClaimType, permissionId));
    }

    ClaimsIdentity claimsIdentity = new(claims, "Mock authentication type");
    ClaimsPrincipal userClaimsPrincipal = new(claimsIdentity);
    AuthenticationState authenticationState = new(userClaimsPrincipal);
    return Task.FromResult(authenticationState);
  }
}
