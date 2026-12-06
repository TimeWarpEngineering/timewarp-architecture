#region Purpose
// Round-trip tests for the admin/roles contracts — the shapes where serialization can diverge.
#endregion

#region Design
// Each test targets a specific deserialization mechanism, not a POCO copy:
// ctor+Guard Responses prove System.Text.Json binds camelCase JSON to constructor parameters
// AND that Guard invariants run during deserialization (a Guid.Empty payload must throw, not
// materialize an invalid Response).
// GetRoles.Response proves the ListResponse<T> envelope (base get-only props via derived ctor).
// GetRole.Query proves source-generated route properties ([ApiRoute] emits RoleId) serialize.
// UpdateRole.Command proves the typed RoleId writes the Guid string and its route keeps the guid
// constraint ({RoleId:RoleId} in [ApiRoute]).
#endregion

namespace RoleContracts_;

internal class CreateRole_Command_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CreateRole_Command_Should>();

  public static Task SerializeAndDeserialize()
  {
    CreateRole.Command command = new()
    {
      Name = "Auditor",
      Description = "Read-only access to financial modules."
    };

    CreateRole.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.Name.ShouldBe(command.Name);
    parsedCommand.Description.ShouldBe(command.Description);
    return Task.CompletedTask;
  }
}

internal class CreateRole_Response_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CreateRole_Response_Should>();

  public static Task SerializeAndDeserialize_Via_Constructor()
  {
    CreateRole.Response response = new(RoleId.From(RoleIds.Administrator));

    CreateRole.Response parsedResponse = ContractSerialization.RoundTrip(response);

    parsedResponse.RoleId.Value.ShouldBe(RoleIds.Administrator);
    return Task.CompletedTask;
  }

  public static Task Reject_EmptyGuid_During_Deserialization()
  {
    const string json = """{"roleId":"00000000-0000-0000-0000-000000000000"}""";

    Should.Throw<Exception>(() =>
      JsonSerializer.Deserialize<CreateRole.Response>(json, ContractSerialization.JsonSerializerOptions));
    return Task.CompletedTask;
  }
}

internal class GetRole_Query_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetRole_Query_Should>();

  public static Task SerializeAndDeserialize_Including_Generated_RouteProperty()
  {
    Guid roleId = Guid.NewGuid();
    GetRole.Query query = new() { RoleId = RoleId.From(roleId) };

    GetRole.Query parsedQuery = ContractSerialization.RoundTrip(query);

    parsedQuery.RoleId.Value.ShouldBe(roleId);
    return Task.CompletedTask;
  }
}

internal class GetRole_Response_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetRole_Response_Should>();

  public static Task SerializeAndDeserialize_Via_Constructor()
  {
    GetRole.Response response = new(
      RoleId.From(RoleIds.Member),
      "Member",
      "Default passkey principal.",
      [PermissionIds.ProfileRead, PermissionIds.SettingsRead]);

    GetRole.Response parsedResponse = ContractSerialization.RoundTrip(response);

    parsedResponse.RoleId.Value.ShouldBe(RoleIds.Member);
    parsedResponse.Name.ShouldBe("Member");
    parsedResponse.Description.ShouldBe("Default passkey principal.");
    parsedResponse.Permissions.ShouldBe([PermissionIds.ProfileRead, PermissionIds.SettingsRead]);
    return Task.CompletedTask;
  }
}

internal class GetRoles_Response_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetRoles_Response_Should>();

  public static Task SerializeAndDeserialize_ListResponse_Envelope()
  {
    GetRoles.RoleDto[] items =
    [
      new(
        RoleId.From(RoleIds.Administrator),
        "Administrator",
        "Tenant admin.",
        [PermissionIds.AdminAccess, PermissionIds.AdminRolesManage]),
      new(RoleId.From(RoleIds.Member), "Member", "Default passkey principal.", [PermissionIds.ProfileRead])
    ];
    GetRoles.Response response = new(totalCount: 4, items);

    GetRoles.Response parsedResponse = ContractSerialization.RoundTrip(response);

    parsedResponse.TotalCount.ShouldBe(4);
    parsedResponse.Items.Length.ShouldBe(2);
    parsedResponse.Items[0].RoleId.Value.ShouldBe(RoleIds.Administrator);
    parsedResponse.Items[0].Name.ShouldBe("Administrator");
    parsedResponse.Items[0].Permissions.ShouldBe([PermissionIds.AdminAccess, PermissionIds.AdminRolesManage]);
    parsedResponse.Items[1].RoleId.Value.ShouldBe(RoleIds.Member);
    parsedResponse.Items[1].Description.ShouldBe("Default passkey principal.");
    parsedResponse.Items[1].Permissions.ShouldBe([PermissionIds.ProfileRead]);
    return Task.CompletedTask;
  }
}

internal class SetRolePermissions_Command_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SetRolePermissions_Command_Should>();

  public static Task SerializeAndDeserialize_Including_Generated_RouteProperty()
  {
    Guid roleId = RoleIds.Developer;
    SetRolePermissions.Command command = new()
    {
      RoleId = RoleId.From(roleId),
      PermissionIds = [PermissionIds.DeveloperAccess, PermissionIds.ProfileRead]
    };

    SetRolePermissions.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.RoleId.Value.ShouldBe(roleId);
    parsedCommand.PermissionIds.ShouldBe(command.PermissionIds);
    return Task.CompletedTask;
  }
}

internal class SetRolePermissions_Response_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SetRolePermissions_Response_Should>();

  public static Task SerializeAndDeserialize()
  {
    SetRolePermissions.Response response = new([PermissionIds.AdminAccess, PermissionIds.AdminRolesRead]);

    SetRolePermissions.Response parsedResponse = ContractSerialization.RoundTrip(response);

    parsedResponse.PermissionIds.ShouldBe([PermissionIds.AdminAccess, PermissionIds.AdminRolesRead]);
    return Task.CompletedTask;
  }
}

internal class UpdateRole_Command_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<UpdateRole_Command_Should>();

  public static Task Write_RoleId_As_Guid_String_And_Round_Trip()
  {
    UpdateRole.Command command = new()
    {
      RoleId = RoleId.From(RoleIds.Developer),
      Name = "Developer",
      Description = "Demos and diagnostics."
    };

    JsonNode jsonNode = JsonNode.Parse(JsonSerializer.Serialize(command, ContractSerialization.JsonSerializerOptions)).ShouldNotBeNull();
    UpdateRole.Command parsedCommand = ContractSerialization.RoundTrip(command);

    jsonNode["roleId"].ShouldNotBeNull().GetValue<string>().ShouldBe(RoleIds.Developer.ToString("D"));
    parsedCommand.RoleId.ShouldBe(command.RoleId);
    return Task.CompletedTask;
  }

  public static Task Route_Carries_The_Guid_Constraint()
  {
    UpdateRole.Command command = new() { RoleId = RoleId.From(RoleIds.Developer) };

    command.GetRoute().ShouldBe($"api/admin/roles/{RoleIds.Developer:D}");
    UpdateRole.Command.RouteTemplate.ShouldBe("api/admin/roles/{RoleId:guid}");
    return Task.CompletedTask;
  }
}
