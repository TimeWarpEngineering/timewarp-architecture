#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211

#region Purpose
// Jaribu runfile proving UpdateRole.Validator rejects empty RoleId, Name, and Description,
// and that Command.From copies a GetRole response including RoleId.
#endregion

#region Design
// From_GetRole_Should_Copy_Name_Description_And_RoleId: Declared apart from the initializer so the
// type is not apparent (IDE0007).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Admin.Roles
{

  using System.Threading.Tasks;
  using FluentValidation.Results;
  using Shouldly;
  using TimeWarp.Architecture.Features;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Validation")]
  internal class UpdateRoleValidator_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateRoleValidator_Given_>();

    public static Task ValidCommand_Should_PassValidation()
    {
      UpdateRole.Command command = new()
      {
        RoleId = RoleIds.MemberRoleId,
        Name = "Courier",
        Description = "Delivers things faster."
      };

      ValidationResult validationResult = new UpdateRole.Validator().Validate(command);
      validationResult.IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task EmptyRoleId_Should_FailValidation()
    {
      UpdateRole.Command command = new()
      {
        RoleId = default,
        Name = "Courier",
        Description = "Delivers things faster."
      };

      ValidationResult validationResult = new UpdateRole.Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(validationFailure => validationFailure.PropertyName == nameof(UpdateRole.Command.RoleId));
      return Task.CompletedTask;
    }

    public static Task EmptyName_Should_FailValidation()
    {
      UpdateRole.Command command = new()
      {
        RoleId = RoleIds.MemberRoleId,
        Name = "",
        Description = "Delivers things faster."
      };

      ValidationResult validationResult = new UpdateRole.Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(validationFailure => validationFailure.PropertyName == nameof(UpdateRole.Command.Name));
      return Task.CompletedTask;
    }

    public static Task EmptyDescription_Should_FailValidation()
    {
      UpdateRole.Command command = new()
      {
        RoleId = RoleIds.MemberRoleId,
        Name = "Courier",
        Description = ""
      };

      ValidationResult validationResult = new UpdateRole.Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(validationFailure => validationFailure.PropertyName == nameof(UpdateRole.Command.Description));
      return Task.CompletedTask;
    }

    public static Task From_GetRole_Should_Copy_Name_Description_And_RoleId()
    {
      GetRole.Response roleResponse = new(
        roleId: RoleIds.AdministratorRoleId,
        name: "Administrator",
        description: "Built-in administrator.",
        permissions: [PermissionIds.AdminRolesRead],
        agentScopes: ["scope.read"]);
      UpdateRole.Command command;
      command = UpdateRole.Command.From(roleResponse);
      command.RoleId.ShouldBe(RoleIds.AdministratorRoleId);
      command.Name.ShouldBe("Administrator");
      command.Description.ShouldBe("Built-in administrator.");
      command.Name = "draft";
      roleResponse.Name.ShouldBe("Administrator");
      return Task.CompletedTask;
    }
  }

}
