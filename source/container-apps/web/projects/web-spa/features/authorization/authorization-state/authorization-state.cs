#region Purpose
// Client-side cache of the signed-in user's role and permission grants (Entra / mock path).
#endregion

#region Design
// Grants are RoleIds Guids + PermissionIds strings (task 182-003 deleted Modules /
// ModuleRequirement). The identity-session path projects permissions from GetCurrentSession
// into claims without this cache. Mock demos still fetch via GetCurrentUser and store Roles +
// Permissions here. Entra is a BFF named-scheme challenge (RFC 219 D10), not a WASM MSAL factory.
// Cacheable (BaseCacheableState, 30s default) so repeated fetches do not thrash.
// Mutable lists stay private so nested action handlers are the only writers; consumers get
// read-only views.
#endregion

namespace TimeWarp.Architecture.Features.Authorization;

[StateAccess]
public sealed partial class AuthorizationState : BaseCacheableState<AuthorizationState>
{
  private List<RoleId>? RolesList { get; set; }
  private List<string>? PermissionsList { get; set; }

  public IReadOnlyList<RoleId>? Roles => RolesList?.AsReadOnly();
  public IReadOnlyList<string>? Permissions => PermissionsList?.AsReadOnly();

  protected override void InitializeState()
  {
    RolesList = null;
    PermissionsList = null;
  }
}
