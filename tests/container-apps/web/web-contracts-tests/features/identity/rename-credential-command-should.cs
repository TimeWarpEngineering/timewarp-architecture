#region Purpose
// Round-trip tests for the identity feature contract RenameCredential_Command: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class RenameCredential_Command_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RenameCredential_Command_Should>();

  public static Task SerializeAndDeserialize_Including_Generated_CredentialId_And_Nickname()
  {
    RenameCredential.Command command = new() { CredentialId = CredentialId.New(), Nickname = "Work laptop" };

    RenameCredential.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.CredentialId.ShouldBe(command.CredentialId);
    parsedCommand.Nickname.ShouldBe("Work laptop");
    return Task.CompletedTask;
  }

  public static Task Route_Is_Rename_Under_The_Credential()
  {
    var credentialId = CredentialId.New();
    RenameCredential.Command command = new() { CredentialId = credentialId, Nickname = "x" };
    command.GetRoute().ShouldBe($"api/identity/credentials/{credentialId.Value:D}/rename");
    RenameCredential.Command.RouteTemplate.ShouldBe("api/identity/credentials/{CredentialId:guid}/rename");
    return Task.CompletedTask;
  }

  public static Task Write_CredentialId_As_A_Guid_String()
  {
    var credentialId = CredentialId.New();
    RenameCredential.Command command = new() { CredentialId = credentialId, Nickname = "x" };

    string json = System.Text.Json.JsonSerializer.Serialize(command, ContractSerialization.JsonSerializerOptions);

    json.ShouldContain($"\"credentialId\":\"{credentialId.Value:D}\"");
    return Task.CompletedTask;
  }
}
