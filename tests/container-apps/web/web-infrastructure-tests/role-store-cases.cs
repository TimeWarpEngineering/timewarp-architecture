#region Purpose
// Exercise the same role operations against a fresh seeded store for each case.
#endregion

namespace StoreContract_;

internal sealed class RoleStoreCases(IRoleStore roleStore)
{
  public async Task NewStore_Should_HoldTheProductRolesWithSeedGrants()
  {
    IReadOnlyList<Role> roles = await roleStore.ListAsync();

    roles.Select(static role => role.Id).ShouldBe(RoleIds.All, ignoreOrder: true);
    foreach (ProductRoleSeed.Entry seedEntry in ProductRoleSeed.Roles)
    {
      Role role = roles.Single(role => role.Id == seedEntry.RoleId);
      role.Name.ShouldBe(seedEntry.Name);
      role.Description.ShouldBe(seedEntry.Description);
      role.Permissions.Select(static permissionGrant => permissionGrant.PermissionId)
        .ShouldBe(RolePermissionSeed.DefaultGrants[seedEntry.RoleId].Distinct(StringComparer.Ordinal), ignoreOrder: true);
      role.AgentScopes.ShouldBeEmpty();
    }
  }

  public async Task Reads_Should_BeSnapshotsUntilUpdate()
  {
    RoleId memberRoleId = RoleIds.MemberRoleId;
    Role firstRole = (await roleStore.FindAsync(memberRoleId)).ShouldNotBeNull();
    firstRole.UpdateDetails("Renamed", "Changed in memory only.");
    firstRole.SetAgentScopes(["identity:read"]);

    Role unchangedRole = (await roleStore.FindAsync(memberRoleId)).ShouldNotBeNull();
    unchangedRole.Name.ShouldBe("Member");
    unchangedRole.AgentScopes.ShouldBeEmpty();

    await roleStore.UpdateAsync(firstRole);
    firstRole.SetAgentScopes([]);
    Role savedRole = (await roleStore.FindAsync(memberRoleId)).ShouldNotBeNull();
    savedRole.Name.ShouldBe("Renamed");
    savedRole.AgentScopes.Select(static agentScopeGrant => agentScopeGrant.Scope).ShouldBe(["identity:read"]);
  }

  public async Task Add_Should_RejectDuplicatesAndFindMany_Should_SkipMissing()
  {
    var role = Role.Create("Auditor", "Read-only access.");
    await roleStore.AddAsync(role);

    await Should.ThrowAsync<InvalidOperationException>(() => roleStore.AddAsync(Role.Create(role.Id, "Again", "Duplicate.")));
    (await roleStore.FindManyAsync([role.Id, RoleId.New(), role.Id])).Select(static role => role.Id).ShouldBe([role.Id]);
    (await roleStore.FindAsync(RoleId.New())).ShouldBeNull();
  }

  public async Task UpdateAndRemove_Should_RejectUnknownIds()
  {
    await Should.ThrowAsync<InvalidOperationException>(() => roleStore.UpdateAsync(Role.Create("Ghost", "Not stored.")));
    await Should.ThrowAsync<InvalidOperationException>(() => roleStore.RemoveAsync(RoleId.New()));
  }

  public async Task Remove_Should_DeleteCustomRolesAndRefuseProductRoles()
  {
    var role = Role.Create("Auditor", "Read-only access.");
    await roleStore.AddAsync(role);

    await roleStore.RemoveAsync(role.Id);
    (await roleStore.FindAsync(role.Id)).ShouldBeNull();

    foreach (RoleId productRoleId in RoleIds.All)
    {
      await Should.ThrowAsync<InvalidOperationException>(() => roleStore.RemoveAsync(productRoleId));
      (await roleStore.FindAsync(productRoleId)).ShouldNotBeNull();
    }
  }

  public async Task Add_and_update_round_trip_details_and_replace_children()
  {
    var role = Role.Create("Auditor", "Read-only access.");
    role.SetPermissions(["profile.read", "settings.read"]);
    role.SetAgentScopes(["identity:read"]);
    await roleStore.AddAsync(role);

    Role loadedRole = (await roleStore.FindAsync(role.Id)).ShouldNotBeNull();
    loadedRole.Name.ShouldBe("Auditor");
    loadedRole.Description.ShouldBe("Read-only access.");
    loadedRole.Permissions.Select(permissionGrant => permissionGrant.PermissionId)
      .ShouldBe(["profile.read", "settings.read"], ignoreOrder: true);
    loadedRole.AgentScopes.Select(agentScopeGrant => agentScopeGrant.Scope).ShouldBe(["identity:read"]);

    loadedRole.UpdateDetails("Reviewer", "Reviews things.");
    loadedRole.SetPermissions(["settings.read", "admin.access"]);
    loadedRole.SetAgentScopes([]);
    await roleStore.UpdateAsync(loadedRole);

    Role savedRole = (await roleStore.FindAsync(role.Id)).ShouldNotBeNull();
    savedRole.Name.ShouldBe("Reviewer");
    savedRole.Description.ShouldBe("Reviews things.");
    savedRole.Permissions.Select(permissionGrant => permissionGrant.PermissionId)
      .ShouldBe(["admin.access", "settings.read"], ignoreOrder: true);
    savedRole.AgentScopes.ShouldBeEmpty();
  }
}
