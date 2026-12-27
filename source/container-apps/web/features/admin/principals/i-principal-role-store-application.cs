#region Purpose
// Web-app port for principal→role assignment (not TimeWarp.Identity Principal roles).
#endregion

#region Design
// Task 147-004 D1: roles live in the web app store, not on the Principal entity / TimeWarp.Identity.
// Empty store for a principal is meaningful (D2): IEffectiveRolesResolver applies the default.
// Member for a human or a missing row, and no role for an agent or a service. This store never
// invents defaults. SetRoleIds replaces the full set
// (D10: empty list allowed). Dual-mode: InMemoryPrincipalRoleStore singleton default;
// EfPrincipalRoleStore scoped when Postgres connection is present (PostgresDbModule).
// First-administrator claim (product): TryClaimFirstAdministratorAsync is the atomic "empty
// deployment → first human passkey create is Administrator" path. No kill-switch config — an
// empty DB is not an asset to protect; redeploy if a stray first create happened. Bootstrap
// PrincipalIds remain break-glass only. Features substrate namespace (not …Features.Admin.Principals):
// Identity (GetCurrentSession), claims transformation, and Admin.Principals all need the port
// without TWA0009 cross-slice.
// TrySetRoleIdsAsync serializes the predicate and replacement across all principals. A false
// predicate leaves the assignments untouched. Read-only test doubles fail closed by default.
// TryClaimFirstAdministratorAsync: If no stored principal yet holds Administrator, assigns
// Administrator + Member to principalId and returns true. Otherwise leaves the store unchanged and
// returns false. Implementations serialize the check+write so concurrent first creates do not all
// win.
#endregion

namespace TimeWarp.Architecture.Features;

public interface IPrincipalRoleStore
{
  Task<IReadOnlyList<RoleId>> GetRoleIdsAsync(PrincipalId principalId, CancellationToken cancellationToken = default);

  Task SetRoleIdsAsync(
    PrincipalId principalId,
    IReadOnlyList<RoleId> roleIds,
    CancellationToken cancellationToken = default);

  Task<bool> TrySetRoleIdsAsync(
    PrincipalId principalId,
    IReadOnlyList<RoleId> roleIds,
    Func<Task<bool>> canWrite,
    CancellationToken cancellationToken = default) =>
    throw new NotSupportedException("This store does not support atomic conditional role replacement.");

  Task<bool> TryClaimFirstAdministratorAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken = default);
}
