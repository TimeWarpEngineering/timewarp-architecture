#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211

#region Purpose
// Jaribu runfile: CreateRole contract round-trip and validator, plus GetRole.Response.Clone
// (task 135; task 134 spike requirement 1; task 489-001).
#endregion

#region Design
// GetRole.Response.Clone sits in this runfile. A new get-role-tests.cs would add a CA1707
// NoWarn above the per-file .tools/timewarp/ganda/audit/suppression-baseline.json. This file already carries it.
// Jaribu's SUT_/Action_Given_ naming convention requires underscores in type/member names (CA1707,
// via the NoWarn preamble above); it also requires a block-scoped namespace (top-level statements
// above cannot be followed by a file-scoped namespace — hence IDE0161 is in the same NoWarn list).
// Both are structural to the multi-mode runfile template, not a style lapse — matches the
// suppression already carried by the tests/ tree's Jaribu precedent (tests/Directory.Build.props),
// expressed here as the standardized runfile preamble directive since this file lives in a product
// folder alongside real slice code, not under tests/.
// EmptyGuidJson_Should_ThrowDuringDeserialization: The ctor Guard is the Response's invariant gate;
// deserialization must not bypass it.
// Clone_Should_KeepRoleId_And_CopyLists: Declared apart from the initializer so the type is not apparent (IDE0007).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Admin.Roles
{

  using System.Text.Json;
  using System.Threading.Tasks;
  using FluentValidation.Results;
  using Shouldly;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Contracts")]
  internal class CreateRoleCommand_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<CreateRoleCommand_Given_>();

    public static Task ValidCommand_Should_RoundTripThroughJson()
    {
      CreateRole.Command command = new()
      {
        Name = "Auditor",
        Description = "Read-only access to financial modules."
      };

      string json = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      CreateRole.Command? parsedCommand = JsonSerializer.Deserialize<CreateRole.Command>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedCommand.ShouldNotBeNull();
      parsedCommand.Name.ShouldBe(command.Name);
      parsedCommand.Description.ShouldBe(command.Description);
      return Task.CompletedTask;
    }
  }

  [TestTag("Contracts")]
  internal class CreateRoleResponse_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<CreateRoleResponse_Given_>();

    public static Task ValidRoleId_Should_RoundTripThroughJson()
    {
      CreateRole.Response response = new(RoleIds.AdministratorRoleId);

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      CreateRole.Response? parsedResponse = JsonSerializer.Deserialize<CreateRole.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedResponse.ShouldNotBeNull();
      parsedResponse.RoleId.ShouldBe(RoleIds.AdministratorRoleId);
      return Task.CompletedTask;
    }

    public static Task EmptyGuidJson_Should_ThrowDuringDeserialization()
    {
      const string json = """{"roleId":"00000000-0000-0000-0000-000000000000"}""";
      Should.Throw<Exception>(() =>
        JsonSerializer.Deserialize<CreateRole.Response>(json, ContractSerializationDefaults.JsonSerializerOptions));
      return Task.CompletedTask;
    }
  }

  [TestTag("Validation")]
  internal class CreateRoleValidator_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<CreateRoleValidator_Given_>();

    public static Task EmptyName_Should_FailValidation()
    {
      CreateRole.Command command = new()
      {
        Name = "",
        Description = "Read-only access to financial modules."
      };

      ValidationResult validationResult = new CreateRole.Validator().Validate(command);

      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(validationFailure => validationFailure.PropertyName == nameof(CreateRole.Command.Name));
      return Task.CompletedTask;
    }

    public static Task ValidCommand_Should_PassValidation()
    {
      CreateRole.Command command = new()
      {
        Name = "Auditor",
        Description = "Read-only access to financial modules."
      };

      ValidationResult validationResult = new CreateRole.Validator().Validate(command);

      validationResult.IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }
  }

  [TestTag("Contracts")]
  internal class GetRoleResponse_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetRoleResponse_Given_>();

    public static Task Clone_Should_KeepRoleId_And_CopyLists()
    {
      RoleId roleId;
      roleId = RoleId.From(System.Guid.Parse("11111111-1111-1111-1111-111111111111"));
      List<string> permissions = ["read"];
      List<string> scopes = ["scope"];
      GetRole.Response response = new(roleId, "Admin", "desc", permissions, scopes);

      GetRole.Response cloneResponse;
      cloneResponse = (GetRole.Response)((System.ICloneable)response).Clone();
      cloneResponse.RoleId.ShouldBe(roleId);
      cloneResponse.Name.ShouldBe("Admin");
      cloneResponse.Permissions.ShouldNotBeSameAs(permissions);
      cloneResponse.AgentScopes.ShouldNotBeSameAs(scopes);
      cloneResponse.Permissions.ShouldBe(["read"]);
      permissions.Add("write");
      cloneResponse.Permissions.Count.ShouldBe(1);
      return Task.CompletedTask;
    }
  }

}
