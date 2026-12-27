#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Host-free coverage of the in-memory Role store: grant read ports.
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
