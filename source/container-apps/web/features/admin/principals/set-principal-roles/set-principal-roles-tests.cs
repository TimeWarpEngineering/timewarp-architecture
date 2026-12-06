#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211

#region Purpose
// Jaribu runfile: SetPrincipalRoles Command/Response round-trip and product-role validation.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Admin.Principals
{

  using System.Text.Json;
  using System.Threading.Tasks;
  using FluentValidation.Results;
  using Shouldly;
  using TimeWarp.Architecture.Features;
  using TimeWarp.Architecture.Features.Admin.Roles;
  using TimeWarp.Identity;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Contracts")]
  internal class SetPrincipalRolesCommand_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SetPrincipalRolesCommand_Given_>();

    public static Task ValidCommand_Should_RoundTripThroughJson()
    {
      SetPrincipalRoles.Command command = new()
      {
        PrincipalId = PrincipalId.New(),
        RoleIds = [RoleIds.MemberRoleId, RoleIds.DeveloperRoleId]
      };

      string json = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      SetPrincipalRoles.Command? parsedCommand =
        JsonSerializer.Deserialize<SetPrincipalRoles.Command>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedCommand.ShouldNotBeNull();
      parsedCommand.PrincipalId.ShouldBe(command.PrincipalId);
      parsedCommand.RoleIds.ShouldBe(command.RoleIds);
      return Task.CompletedTask;
    }

    public static Task EmptyRoleIds_Should_PassValidation()
    {
      SetPrincipalRoles.Command command = new()
      {
        PrincipalId = PrincipalId.New(),
        RoleIds = []
      };

      ValidationResult validationResult = new SetPrincipalRoles.Validator().Validate(command);
      validationResult.IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task UnknownRoleId_Should_FailValidation()
    {
      SetPrincipalRoles.Command command = new()
      {
        PrincipalId = PrincipalId.New(),
        RoleIds = [RoleId.From(Guid.Parse("99999999-9999-9999-9999-999999999999"))]
      };

      ValidationResult validationResult = new SetPrincipalRoles.Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }
  }

  [TestTag("Contracts")]
  internal class SetPrincipalRolesResponse_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SetPrincipalRolesResponse_Given_>();

    public static Task ValidResponse_Should_RoundTripThroughJson()
    {
      SetPrincipalRoles.Response response = new([RoleIds.AdministratorRoleId]);

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      SetPrincipalRoles.Response? parsedResponse =
        JsonSerializer.Deserialize<SetPrincipalRoles.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedResponse.ShouldNotBeNull();
      parsedResponse.RoleIds.ShouldBe([RoleIds.AdministratorRoleId]);
      return Task.CompletedTask;
    }
  }
}
