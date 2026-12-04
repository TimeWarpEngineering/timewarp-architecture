#region Purpose
// Round-trip tests for the identity feature contract AddPasskey_Command: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class AddPasskey_Command_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AddPasskey_Command_Should>();

  public static Task SerializeAndDeserialize_Including_Optional_Nickname()
  {
    AddPasskey.Command command = new()
    {
      CredentialId = "AQIDBA",
      ClientDataJson = "eyJ0eXBlIjoid2ViYXV0aG4uY3JlYXRlIn0",
      AttestationObject = "o2NmbXRkbm9uZQ",
      Nickname = "MacBook",
      AuthenticatorAttachment = "platform",
      Transports = ["internal", "hybrid"]
    };

    AddPasskey.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.CredentialId.ShouldBe(command.CredentialId);
    parsedCommand.ClientDataJson.ShouldBe(command.ClientDataJson);
    parsedCommand.AttestationObject.ShouldBe(command.AttestationObject);
    parsedCommand.Nickname.ShouldBe("MacBook");
    parsedCommand.AuthenticatorAttachment.ShouldBe("platform");
    parsedCommand.Transports.ShouldBe(["internal", "hybrid"]);
    return Task.CompletedTask;
  }

  public static Task SerializeAndDeserialize_Without_Nickname()
  {
    AddPasskey.Command command = new()
    {
      CredentialId = "AQIDBA",
      ClientDataJson = "eyJ0eXBlIjoid2ViYXV0aG4uY3JlYXRlIn0",
      AttestationObject = "o2NmbXRkbm9uZQ"
    };

    AddPasskey.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.Nickname.ShouldBeNull();
    return Task.CompletedTask;
  }
}
