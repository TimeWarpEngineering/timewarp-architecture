#region Purpose
// Shared lockout helpers: protected-core on Administrator permissions and last-admin detection.
#endregion

#region Design
// Task 182-004: guards live in handlers (not dumb stores). This type holds pure checks and
// SharedProblemDetails factories so SetRolePermissions and SetPrincipalRoles stay thin and
// host-free tests can exercise the rules without spinning a host.
// Protected-core: system role Administrator must retain RolePermissionSeed.AdminPermissions.
// Last-admin: reject an assignment or role permission change with 409 if it would leave
// no active human with admin.principals.manage through their effective roles.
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
      "Cannot remove the last active human who holds a role granting "
      + $"{PermissionIds.AdminPrincipalsManage}. Grant that permission to another active human first."
  };

  public static async Task<bool> CanReplacePermissionsAsync(
    RoleId roleId,
    IReadOnlyList<string> requestedPermissionIds,
    IPrincipalStore principalStore,
    IEffectiveRolesResolver effectiveRolesResolver,
    IRolePermissionStore rolePermissionStore,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(requestedPermissionIds);
    ArgumentNullException.ThrowIfNull(principalStore);
    ArgumentNullException.ThrowIfNull(effectiveRolesResolver);
    if (requestedPermissionIds.Contains(PermissionIds.AdminPrincipalsManage, StringComparer.Ordinal)
        || !await RolesGrantPermissionAsync(
          [roleId], PermissionIds.AdminPrincipalsManage, rolePermissionStore, cancellationToken).ConfigureAwait(false))
    {
      return true;
    }

    bool affectsActiveHuman = false;
    foreach (Principal principal in await principalStore.ListPrincipalsAsync(cancellationToken).ConfigureAwait(false))
    {
      if (!principal.IsActive || principal.PrincipalKind != PrincipalKind.Human) continue;
      IReadOnlyList<RoleId> effective = await effectiveRolesResolver
        .GetEffectiveRoleIdsAsync(principal.Id, cancellationToken).ConfigureAwait(false);
      affectsActiveHuman |= effective.Contains(roleId);
      if (await RolesGrantPermissionAsync(
        [.. effective.Where(otherRoleId => otherRoleId != roleId)], PermissionIds.AdminPrincipalsManage,
        rolePermissionStore, cancellationToken).ConfigureAwait(false))
      {
        return true;
      }
    }

    return !affectsActiveHuman;
  }

  public static async Task<bool> CanReplaceRolesAsync(
    Principal targetPrincipal,
    IReadOnlyList<RoleId> proposedStoredRoleIds,
    IPrincipalStore principalStore,
    IEffectiveRolesResolver effectiveRolesResolver,
    IRolePermissionStore rolePermissionStore,
    BootstrapAdministratorOptions bootstrapAdministratorOptions,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(targetPrincipal);
    ArgumentNullException.ThrowIfNull(bootstrapAdministratorOptions);
    PrincipalId? soleAdministratorPrincipalId = await FindSoleAdministratorAsync(
      principalStore, effectiveRolesResolver, rolePermissionStore, cancellationToken).ConfigureAwait(false);
    if (soleAdministratorPrincipalId != targetPrincipal.Id) return true;

    HashSet<PrincipalId> bootstrapIds = ParseBootstrapPrincipalIds(
      bootstrapAdministratorOptions.BootstrapAdministratorPrincipalIds);
    IReadOnlyList<RoleId> proposedEffective = SimulateEffectiveRoles(
      targetPrincipal.Id, proposedStoredRoleIds,
      (await principalStore.ResolveSuccessorsAsync(bootstrapIds, cancellationToken).ConfigureAwait(false)).Values.ToHashSet(),
      targetPrincipal.PrincipalKind);
    return await RolesGrantPermissionAsync(
      proposedEffective, PermissionIds.AdminPrincipalsManage, rolePermissionStore, cancellationToken).ConfigureAwait(false);
  }

  public static async Task<PrincipalId?> FindSoleAdministratorAsync(
    IPrincipalStore principalStore,
    IEffectiveRolesResolver effectiveRolesResolver,
    IRolePermissionStore rolePermissionStore,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(principalStore);
    ArgumentNullException.ThrowIfNull(effectiveRolesResolver);
    PrincipalId? soleAdministratorPrincipalId = null;
    foreach (Principal principal in await principalStore.ListPrincipalsAsync(cancellationToken).ConfigureAwait(false))
    {
      if (!principal.IsActive || principal.PrincipalKind != PrincipalKind.Human) continue;
      IReadOnlyList<RoleId> effective = await effectiveRolesResolver
        .GetEffectiveRoleIdsAsync(principal.Id, cancellationToken).ConfigureAwait(false);
      if (!await RolesGrantPermissionAsync(
        effective, PermissionIds.AdminPrincipalsManage, rolePermissionStore, cancellationToken).ConfigureAwait(false))
      {
        continue;
      }

      if (soleAdministratorPrincipalId is not null) return null;
      soleAdministratorPrincipalId = principal.Id;
    }

    return soleAdministratorPrincipalId;
  }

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
