#region Purpose
// EF-mapped row: one product role Guid assigned to one principal (durable principal→role grants).
#endregion

#region Design
// PrincipalRoleAssignmentsModel supplies the composite key and private constructor for this host-owned row.
// Task 147-006: host-owned join row, not on TimeWarp.Identity Principal. Composite key
// (PrincipalId, RoleId); no navigation properties. Logical link to identity.principals (no FK)
// so migrations and store replace-set stay simple; orphaned role rows if a principal is
// deleted elsewhere are acceptable until a delete cascade story exists.
// Features substrate namespace — same as IPrincipalRoleStore (Identity + Admin without TWA0009).
#endregion

namespace TimeWarp.Architecture.Features;

public sealed partial class PrincipalRoleAssignment
{
  public static PrincipalRoleAssignment Create(PrincipalId principalId, Admin.Roles.RoleId roleId) =>
    new(principalId, roleId);
}
