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
    RenameCredential.Command command = new() { CredentialId = Guid.NewGuid(), Nickname = "Work laptop" };

    RenameCredential.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.CredentialId.ShouldBe(command.CredentialId);
    parsedCommand.Nickname.ShouldBe("Work laptop");
    return Task.CompletedTask;
  }

  public static Task Route_Is_Rename_Under_The_Credential()
  {
    Guid id = Guid.NewGuid();
    RenameCredential.Command command = new() { CredentialId = id, Nickname = "x" };
    command.GetRoute().ShouldBe($"api/identity/credentials/{id}/rename");
    return Task.CompletedTask;
  }
}
