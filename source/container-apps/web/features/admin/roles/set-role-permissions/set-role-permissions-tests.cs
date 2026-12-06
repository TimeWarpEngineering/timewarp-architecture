#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Host-free round-trip/validation for SetRolePermissions plus ProtectedCoreConflict unit coverage
// and the task-206 pin that AdminPermissions matches every admin.* catalog id.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Admin.Roles
{

  using System.Collections.Generic;
  using System.Text.Json;
  using System.Threading.Tasks;
  using FluentValidation.Results;
  using Shouldly;
  using TimeWarp.Architecture.Authorization;
  using TimeWarp.Architecture.Features;
  using TimeWarp.Architecture.Features.Admin.Roles.Application;
  using TimeWarp.Architecture.Features.Admin.Roles.Domain;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Contracts")]
  internal class SetRolePermissionsCommand_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SetRolePermissionsCommand_Given_>();

    public static Task ValidCommand_Should_RoundTripThroughJson()
    {
      SetRolePermissions.Command command = new()
      {
        RoleId = RoleIds.AdministratorRoleId,
        PermissionIds = [PermissionIds.AdminAccess, PermissionIds.ProfileRead]
      };

      string json = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      SetRolePermissions.Command? parsedCommand =
        JsonSerializer.Deserialize<SetRolePermissions.Command>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedCommand.ShouldNotBeNull();
      parsedCommand.RoleId.ShouldBe(command.RoleId);
      parsedCommand.PermissionIds.ShouldBe(command.PermissionIds);
      return Task.CompletedTask;
    }

    public static Task EmptyPermissionIds_Should_PassValidation()
    {
      SetRolePermissions.Command command = new()
      {
        RoleId = RoleIds.MemberRoleId,
        PermissionIds = []
      };

      ValidationResult validationResult = new SetRolePermissions.Validator().Validate(command);
      validationResult.IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task UnknownPermissionId_Should_FailValidation()
    {
      SetRolePermissions.Command command = new()
      {
        RoleId = RoleIds.MemberRoleId,
        PermissionIds = ["not.a.permission"]
      };

      ValidationResult validationResult = new SetRolePermissions.Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task EmptyRoleId_Should_FailValidation()
    {
      SetRolePermissions.Command command = new()
      {
        RoleId = default,
        PermissionIds = [PermissionIds.ProfileRead]
      };

      ValidationResult validationResult = new SetRolePermissions.Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }
  }

  [TestTag("Contracts")]
  internal class SetRolePermissionsResponse_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SetRolePermissionsResponse_Given_>();

    public static Task ValidResponse_Should_RoundTripThroughJson()
    {
      SetRolePermissions.Response response = new([PermissionIds.AdminAccess, PermissionIds.AdminRolesManage]);

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      SetRolePermissions.Response? parsedResponse =
        JsonSerializer.Deserialize<SetRolePermissions.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedResponse.ShouldNotBeNull();
      parsedResponse.PermissionIds.ShouldBe([PermissionIds.AdminAccess, PermissionIds.AdminRolesManage]);
      return Task.CompletedTask;
    }
  }

  [TestTag("Application")]
  internal class AdminLockoutGuards_ProtectedCore_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AdminLockoutGuards_ProtectedCore_Given_>();

    public static Task Administrator_Stripping_RolesManage_Should_Conflict()
    {
      List<string> withoutManage =
      [
        PermissionIds.AdminAccess,
        PermissionIds.AdminRolesRead,
        PermissionIds.AdminPrincipalsRead,
        PermissionIds.AdminPrincipalsManage,
        PermissionIds.ProfileRead,
        PermissionIds.SettingsRead,
      ];

      SharedProblemDetails? sharedProblemDetails = AdminLockoutGuards.ProtectedCoreConflict(
        RoleIds.AdministratorRoleId,
        withoutManage);

      sharedProblemDetails.ShouldNotBeNull();
      sharedProblemDetails.Status.ShouldBe(409);
      sharedProblemDetails.Title.ShouldBe("Protected core permissions");
      sharedProblemDetails.Detail.ShouldNotBeNull();
      sharedProblemDetails.Detail.ShouldContain(PermissionIds.AdminRolesManage);
      return Task.CompletedTask;
    }

    public static Task Administrator_With_Full_AdminPermissions_Should_Allow()
    {
      List<string> full = [.. RolePermissionSeed.DefaultGrants[RoleIds.AdministratorRoleId]];

      SharedProblemDetails? sharedProblemDetails = AdminLockoutGuards.ProtectedCoreConflict(
        RoleIds.AdministratorRoleId,
        full);

      sharedProblemDetails.ShouldBeNull();
      return Task.CompletedTask;
    }

    public static Task Member_Empty_Permissions_Should_Allow()
    {
      SharedProblemDetails? sharedProblemDetails = AdminLockoutGuards.ProtectedCoreConflict(
        RoleIds.MemberRoleId,
        []);

      sharedProblemDetails.ShouldBeNull();
      return Task.CompletedTask;
    }

    public static Task AdminPermissions_Should_Match_Every_Admin_Prefix_Id()
    {
      List<string> adminPrefixIds = [];
      foreach (string permissionId in PermissionIds.All)
      {
        if (PermissionIds.Prefix(permissionId) == "admin")
        {
          adminPrefixIds.Add(permissionId);
        }
      }

      RolePermissionSeed.AdminPermissions.ShouldBe(adminPrefixIds);
      return Task.CompletedTask;
    }
  }

  [TestTag("Application")]
  internal class AdminLockoutGuards_LastAdmin_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AdminLockoutGuards_LastAdmin_Given_>();

    public static async Task Administrator_Role_Should_Grant_PrincipalsManage()
    {
      InMemoryRolePermissionStore inMemoryRolePermissionStore = new(new InMemoryRoleStore());
      bool granted = await AdminLockoutGuards.RolesGrantPermissionAsync(
        [RoleIds.AdministratorRoleId],
        PermissionIds.AdminPrincipalsManage,
        inMemoryRolePermissionStore);

      granted.ShouldBeTrue();
    }

    public static async Task Member_Only_Should_Not_Grant_PrincipalsManage()
    {
      InMemoryRolePermissionStore inMemoryRolePermissionStore = new(new InMemoryRoleStore());
      bool granted = await AdminLockoutGuards.RolesGrantPermissionAsync(
        [RoleIds.MemberRoleId],
        PermissionIds.AdminPrincipalsManage,
        inMemoryRolePermissionStore);

      granted.ShouldBeFalse();
    }

    public static Task SimulateEffective_Empty_Should_Be_Member()
    {
      PrincipalId principalId = PrincipalId.New();
      IReadOnlyList<RoleId> effective = AdminLockoutGuards.SimulateEffectiveRoles(
        principalId,
        storedRoleIds: [],
        bootstrapPrincipalIdsReadOnlySet: new HashSet<PrincipalId>());

      effective.ShouldBe([RoleIds.MemberRoleId]);
      return Task.CompletedTask;
    }

    public static Task SimulateEffective_RolelessAgent_Should_BeEmpty()
    {
      PrincipalId principalId = PrincipalId.New();
      IReadOnlyList<RoleId> effective = AdminLockoutGuards.SimulateEffectiveRoles(
        principalId,
        storedRoleIds: [],
        bootstrapPrincipalIdsReadOnlySet: new HashSet<PrincipalId>(),
        PrincipalKind.Agent);

      effective.ShouldBeEmpty();
      return Task.CompletedTask;
    }

    public static async Task EmptyEffective_Should_NotSubstituteMember()
    {
      InMemoryRoleStore inMemoryRoleStore = new();
      Role memberRole = (await inMemoryRoleStore.FindAsync(RoleIds.MemberRoleId)).ShouldNotBeNull();
      memberRole.SetPermissions([PermissionIds.AdminPrincipalsManage]);
      await inMemoryRoleStore.UpdateAsync(memberRole);
      InMemoryRolePermissionStore inMemoryRolePermissionStore = new(inMemoryRoleStore);

      bool granted = await AdminLockoutGuards.RolesGrantPermissionAsync(
        [],
        PermissionIds.AdminPrincipalsManage,
        inMemoryRolePermissionStore);

      granted.ShouldBeFalse();
    }

    public static Task LastAdministratorConflict_Should_Be_409()
    {
      SharedProblemDetails sharedProblemDetails = AdminLockoutGuards.LastAdministratorConflict();
      sharedProblemDetails.Status.ShouldBe(409);
      sharedProblemDetails.Title.ShouldBe("Last administrator");
      return Task.CompletedTask;
    }
  }
}
