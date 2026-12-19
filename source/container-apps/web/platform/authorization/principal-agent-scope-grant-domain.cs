#region Purpose
// EF-mapped row: one agent scope granted directly on a principal.
#endregion

#region Design
// PrincipalAgentScopeGrantsModel supplies the composite key and private constructor for this host-owned row.
// Task 466: host-owned join row, mirror of PrincipalRoleAssignment. Composite key
// (PrincipalId, Scope). No navigation properties and no FK, so a deleted principal can leave
// orphaned rows until a delete-cascade story exists. Platform cluster so Identity and Admin
// stay free of TWA0009.
#endregion

namespace TimeWarp.Architecture.Authorization;

public sealed partial class PrincipalAgentScopeGrant
{
  public static PrincipalAgentScopeGrant Create(PrincipalId principalId, string scope) =>
    new(principalId, scope);
}
