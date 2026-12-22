#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Host-free coverage of the in-memory Role store: product-role seed, snapshot reads, write errors, delete guard, read ports.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Admin.Roles
{

  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Architecture.Authorization;
  using TimeWarp.Architecture.Features;
  using TimeWarp.Architecture.Features.Admin.Roles.Application;
  using TimeWarp.Architecture.Features.Admin.Roles.Domain;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Application")]
  internal class InMemoryRoleStore_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<InMemoryRoleStore_Given_>();

    public static async Task NewStore_Should_HoldTheProductRolesWithSeedGrants()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      IReadOnlyList<Role> roles = await inMemoryRoleStore.ListAsync();

      roles.Select(static role => role.Id).ShouldBe(RoleIds.All, ignoreOrder: true);
      foreach (ProductRoleSeed.Entry seedEntry in ProductRoleSeed.Roles)
      {
        Role role = roles.Single(role => role.Id == seedEntry.RoleId);
        role.Name.ShouldBe(seedEntry.Name);
        role.Description.ShouldBe(seedEntry.Description);
        role.Permissions.Select(static permissionGrant => permissionGrant.PermissionId)
          .ShouldBe(RolePermissionSeed.DefaultGrants[seedEntry.RoleId].Distinct(StringComparer.Ordinal));
        role.AgentScopes.ShouldBeEmpty();
      }
    }

    public static async Task Reads_Should_BeSnapshotsUntilUpdate()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      RoleId memberRoleId = RoleIds.MemberRoleId;
      Role firstRole = (await inMemoryRoleStore.FindAsync(memberRoleId)).ShouldNotBeNull();
      firstRole.UpdateDetails("Renamed", "Changed in memory only.");
      firstRole.SetAgentScopes(["identity:read"]);

      Role unchangedRole = (await inMemoryRoleStore.FindAsync(memberRoleId)).ShouldNotBeNull();
      unchangedRole.Name.ShouldBe("Member");
      unchangedRole.AgentScopes.ShouldBeEmpty();

      await inMemoryRoleStore.UpdateAsync(firstRole);
      firstRole.SetAgentScopes([]);
      Role savedRole = (await inMemoryRoleStore.FindAsync(memberRoleId)).ShouldNotBeNull();
      savedRole.Name.ShouldBe("Renamed");
      savedRole.AgentScopes.Select(static agentScopeGrant => agentScopeGrant.Scope).ShouldBe(["identity:read"]);
    }

    public static async Task Add_Should_RejectDuplicatesAndFindMany_Should_SkipMissing()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      var role = Role.Create("Auditor", "Read-only access.");
      await inMemoryRoleStore.AddAsync(role);

      await Should.ThrowAsync<InvalidOperationException>(() => inMemoryRoleStore.AddAsync(Role.Create(role.Id, "Again", "Duplicate.")));
      (await inMemoryRoleStore.FindManyAsync([role.Id, RoleId.New(), role.Id])).Select(static role => role.Id).ShouldBe([role.Id]);
      (await inMemoryRoleStore.FindAsync(RoleId.New())).ShouldBeNull();
    }

    public static async Task UpdateAndRemove_Should_RejectUnknownIds()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      await Should.ThrowAsync<InvalidOperationException>(() => inMemoryRoleStore.UpdateAsync(Role.Create("Ghost", "Not stored.")));
      await Should.ThrowAsync<InvalidOperationException>(() => inMemoryRoleStore.RemoveAsync(RoleId.New()));
    }

    public static async Task Remove_Should_DeleteCustomRolesAndRefuseProductRoles()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      var role = Role.Create("Auditor", "Read-only access.");
      await inMemoryRoleStore.AddAsync(role);

      await inMemoryRoleStore.RemoveAsync(role.Id);
      (await inMemoryRoleStore.FindAsync(role.Id)).ShouldBeNull();

      foreach (RoleId productRoleId in RoleIds.All)
      {
        await Should.ThrowAsync<InvalidOperationException>(() => inMemoryRoleStore.RemoveAsync(productRoleId));
        (await inMemoryRoleStore.FindAsync(productRoleId)).ShouldNotBeNull();
      }
    }

    public static async Task ReadPorts_Should_SeeAggregateWrites()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      InMemoryRolePermissionStore inMemoryRolePermissionStore = new(inMemoryRoleStore);
      InMemoryRoleAgentScopeStore inMemoryRoleAgentScopeStore = new(inMemoryRoleStore);

      Role developerRole = (await inMemoryRoleStore.FindAsync(RoleIds.DeveloperRoleId)).ShouldNotBeNull();
      developerRole.SetPermissions([PermissionIds.DeveloperAccess]);
      developerRole.SetAgentScopes(["feedback:read"]);
      await inMemoryRoleStore.UpdateAsync(developerRole);

      (await inMemoryRolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.DeveloperRoleId)).ShouldBe([PermissionIds.DeveloperAccess]);
      (await inMemoryRolePermissionStore.GetPermissionIdsForRoleAsync(RoleId.New())).ShouldBeEmpty();
      (await inMemoryRoleAgentScopeStore.GetScopesForRoleAsync(RoleIds.DeveloperRoleId)).ShouldBe(["feedback:read"]);
      IReadOnlyDictionary<RoleId, IReadOnlyList<string>> batch =
        await inMemoryRoleAgentScopeStore.GetScopesForRolesAsync([RoleIds.DeveloperRoleId, RoleIds.MemberRoleId, RoleId.New()]);
      batch.Keys.ShouldBe([RoleIds.DeveloperRoleId]);
    }
  }

}
