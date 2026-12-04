#region Purpose
// Round-trip tests for the identity feature contract RevokeCredential_Command: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class RevokeCredential_Command_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RevokeCredential_Command_Should>();

  public static Task SerializeAndDeserialize_Including_Generated_RouteProperty()
  {
    RevokeCredential.Command command = new() { CredentialId = Guid.NewGuid() };

    RevokeCredential.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.CredentialId.ShouldBe(command.CredentialId);
    return Task.CompletedTask;
  }
}
