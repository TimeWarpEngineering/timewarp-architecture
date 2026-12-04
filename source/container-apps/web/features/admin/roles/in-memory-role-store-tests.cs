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

      roles.Select(static role => role.Id.Value).ShouldBe(RoleIds.All, ignoreOrder: true);
      foreach (ProductRoleSeed.Entry seedEntry in ProductRoleSeed.Roles)
      {
        Role role = roles.Single(role => role.Id.Value == seedEntry.Id);
        role.Name.ShouldBe(seedEntry.Name);
        role.Description.ShouldBe(seedEntry.Description);
        role.Permissions.Select(static permission => permission.PermissionId)
          .ShouldBe(RolePermissionSeed.DefaultGrants[seedEntry.Id].Distinct(StringComparer.Ordinal));
        role.AgentScopes.ShouldBeEmpty();
      }
    }

    public static async Task Reads_Should_BeSnapshotsUntilUpdate()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      var memberRoleId = RoleId.From(RoleIds.Member);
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
      savedRole.AgentScopes.Select(static scope => scope.Scope).ShouldBe(["identity:read"]);
    }

    public static async Task Add_Should_RejectDuplicatesAndFindMany_Should_SkipMissing()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      var role = Role.Create("Auditor", "Read-only access.");
      await inMemoryRoleStore.AddAsync(role);

      await Should.ThrowAsync<InvalidOperationException>(() => inMemoryRoleStore.AddAsync(Role.Create(role.Id, "Again", "Duplicate.")));
      (await inMemoryRoleStore.FindManyAsync([role.Id, RoleId.New(), role.Id])).Select(static found => found.Id).ShouldBe([role.Id]);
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

      foreach (Guid productRoleId in RoleIds.All)
      {
        await Should.ThrowAsync<InvalidOperationException>(() => inMemoryRoleStore.RemoveAsync(RoleId.From(productRoleId)));
        (await inMemoryRoleStore.FindAsync(RoleId.From(productRoleId))).ShouldNotBeNull();
      }
    }

    public static async Task ReadPorts_Should_SeeAggregateWrites()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      InMemoryRolePermissionStore inMemoryRolePermissionStore = new(inMemoryRoleStore);
      InMemoryRoleAgentScopeStore inMemoryRoleAgentScopeStore = new(inMemoryRoleStore);

      Role developerRole = (await inMemoryRoleStore.FindAsync(RoleId.From(RoleIds.Developer))).ShouldNotBeNull();
      developerRole.SetPermissions([PermissionIds.DeveloperAccess]);
      developerRole.SetAgentScopes(["feedback:read"]);
      await inMemoryRoleStore.UpdateAsync(developerRole);

      (await inMemoryRolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.Developer)).ShouldBe([PermissionIds.DeveloperAccess]);
      (await inMemoryRolePermissionStore.GetPermissionIdsForRoleAsync(Guid.NewGuid())).ShouldBeEmpty();
      (await inMemoryRoleAgentScopeStore.GetScopesForRoleAsync(RoleIds.Developer)).ShouldBe(["feedback:read"]);
      IReadOnlyDictionary<Guid, IReadOnlyList<string>> batch =
        await inMemoryRoleAgentScopeStore.GetScopesForRolesAsync([RoleIds.Developer, RoleIds.Member, Guid.NewGuid()]);
      batch.Keys.ShouldBe([RoleIds.Developer]);
    }
  }

}
