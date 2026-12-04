#region Purpose
// Round-trip tests for the identity feature contract CompletePasskeyRegistration_Command: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class CompletePasskeyRegistration_Command_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CompletePasskeyRegistration_Command_Should>();

  public static Task SerializeAndDeserialize()
  {
    CompletePasskeyRegistration.Command command = new()
    {
      CredentialId = "AQIDBA",
      ClientDataJson = "eyJ0eXBlIjoid2ViYXV0aG4uY3JlYXRlIn0",
      AttestationObject = "o2NmbXRkbm9uZQ"
    };

    CompletePasskeyRegistration.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.CredentialId.ShouldBe(command.CredentialId);
    parsedCommand.ClientDataJson.ShouldBe(command.ClientDataJson);
    parsedCommand.AttestationObject.ShouldBe(command.AttestationObject);
    return Task.CompletedTask;
  }
}
