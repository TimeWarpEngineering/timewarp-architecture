#region Purpose
// Round-trip tests for the identity feature contract AddAgentKey_Command: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class AddAgentKey_Command_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AddAgentKey_Command_Should>();

  public static Task SerializeAndDeserialize_Including_Optional_Nickname()
  {
    AddAgentKey.Command command = new()
    {
      PublicKey = "AQIDBA",
      Challenge = "BQYHCA",
      Signature = "CQoLDA",
      Nickname = "prod-worker-4"
    };

    AddAgentKey.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.PublicKey.ShouldBe(command.PublicKey);
    parsedCommand.Challenge.ShouldBe(command.Challenge);
    parsedCommand.Signature.ShouldBe(command.Signature);
    parsedCommand.Nickname.ShouldBe("prod-worker-4");
    return Task.CompletedTask;
  }

  public static Task SerializeAndDeserialize_Without_Nickname()
  {
    AddAgentKey.Command command = new()
    {
      PublicKey = "AQIDBA",
      Challenge = "BQYHCA",
      Signature = "CQoLDA"
    };

    AddAgentKey.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.Nickname.ShouldBeNull();
    return Task.CompletedTask;
  }
}
