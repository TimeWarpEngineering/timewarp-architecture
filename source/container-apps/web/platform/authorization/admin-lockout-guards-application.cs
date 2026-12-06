#region Purpose
// Shared lockout helpers: protected-core on Administrator permissions and last-admin detection.
#endregion

#region Design
// Task 182-004: guards live in handlers (not dumb stores). This type holds pure checks and
// SharedProblemDetails factories so SetRolePermissions and SetPrincipalRoles stay thin and
// host-free tests can exercise the rules without spinning a host.
// Protected-core: system role Administrator must retain RolePermissionSeed.AdminPermissions.
// Last-admin: demoting the sole principal who can grant admin.principals.manage → 409.
// RolesGrantPermissionAsync expands role → permission via IRolePermissionStore only (no scheme
// gate) so admin UI writes evaluate the same membership the evaluator would for human sessions.
// SimulateEffectiveRoles mirrors EffectiveRolesResolver (roleless human → Member; roleless agent
// or service → no role; bootstrap still unions Administrator and Member). Callers pass that
// effective list to RolesGrantPermissionAsync, which does not apply the default a second time.
// A proposed SetPrincipalRoles outcome then matches post-write resolution without mutating the store.
// Platform cluster so Admin.Roles and Admin.Principals share it without TWA0009.
#endregion

namespace TimeWarp.Architecture.Authorization;

public static class AdminLockoutGuards
{
  public static SharedProblemDetails? ProtectedCoreConflict(
    RoleId roleId,
    IReadOnlyList<string> requestedPermissionIds)
  {
    ArgumentNullException.ThrowIfNull(requestedPermissionIds);

    if (roleId != RoleIds.AdministratorRoleId)
    {
      return null;
    }

    var requested = new HashSet<string>(requestedPermissionIds, StringComparer.Ordinal);
    var missing = RolePermissionSeed.AdminPermissions
      .Where(permissionId => !requested.Contains(permissionId))
      .ToList();

    if (missing.Count == 0)
    {
      return null;
    }

    return new SharedProblemDetails
    {
      Title = "Protected core permissions",
      Status = 409,
      Detail =
        "The Administrator role must retain all core admin permissions "
        + $"({string.Join(", ", RolePermissionSeed.AdminPermissions)}). "
        + $"Missing: {string.Join(", ", missing)}."
    };
  }

  public static SharedProblemDetails LastAdministratorConflict() => new()
  {
    Title = "Last administrator",
    Status = 409,
    Detail =
      "Cannot remove the last principal who holds a role granting "
      + $"{PermissionIds.AdminPrincipalsManage}. Grant that permission to another principal first."
  };

  public static async Task<bool> RolesGrantPermissionAsync(
    IReadOnlyList<RoleId> roleIds,
    string permissionId,
    IRolePermissionStore rolePermissionStore,
    CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(permissionId);
    ArgumentNullException.ThrowIfNull(rolePermissionStore);

    foreach (RoleId roleId in roleIds)
    {
      IReadOnlyList<string> granted = await rolePermissionStore
        .GetPermissionIdsForRoleAsync(roleId, cancellationToken)
        .ConfigureAwait(false);

      if (granted.Contains(permissionId, StringComparer.Ordinal))
      {
        return true;
      }
    }

    return false;
  }

  public static IReadOnlyList<RoleId> SimulateEffectiveRoles(
    PrincipalId principalId,
    IReadOnlyList<RoleId> storedRoleIds,
    IReadOnlySet<PrincipalId> bootstrapPrincipalIdsReadOnlySet,
    PrincipalKind principalKind = PrincipalKind.Human)
  {
    ArgumentNullException.ThrowIfNull(storedRoleIds);
    ArgumentNullException.ThrowIfNull(bootstrapPrincipalIdsReadOnlySet);

    HashSet<RoleId> effective;
    if (storedRoleIds.Count == 0)
    {
      effective = principalKind == PrincipalKind.Human
        ? [RoleIds.MemberRoleId]
        : [];
    }
    else
    {
      effective = [.. storedRoleIds];
    }

    if (bootstrapPrincipalIdsReadOnlySet.Contains(principalId))
    {
      effective.Add(RoleIds.AdministratorRoleId);
      effective.Add(RoleIds.MemberRoleId);
    }

    return RoleIds.All.Where(effective.Contains).ToArray();
  }

  public static HashSet<PrincipalId> ParseBootstrapPrincipalIds(IEnumerable<string>? rawIds)
  {
    var set = new HashSet<PrincipalId>();
    foreach (string raw in rawIds ?? [])
    {
      if (Guid.TryParse(raw, out Guid guid) && guid != Guid.Empty)
      {
        set.Add(PrincipalId.From(guid));
      }
    }

    return set;
  }
}
