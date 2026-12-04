#region Purpose
// Round-trip tests for the identity feature contract CompleteAgentKeyRegistration_Command: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class CompleteAgentKeyRegistration_Command_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CompleteAgentKeyRegistration_Command_Should>();

  public static Task SerializeAndDeserialize_Including_Optional_Nickname()
  {
    CompleteAgentKeyRegistration.Command command = new()
    {
      PublicKey = "AQIDBA",
      Challenge = "BQYHCA",
      Signature = "CQoLDA",
      Nickname = "prod-worker-3"
    };

    CompleteAgentKeyRegistration.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.PublicKey.ShouldBe(command.PublicKey);
    parsedCommand.Challenge.ShouldBe(command.Challenge);
    parsedCommand.Signature.ShouldBe(command.Signature);
    parsedCommand.Nickname.ShouldBe(command.Nickname);
    return Task.CompletedTask;
  }

  public static Task SerializeAndDeserialize_Without_Nickname()
  {
    CompleteAgentKeyRegistration.Command command = new()
    {
      PublicKey = "AQIDBA",
      Challenge = "BQYHCA",
      Signature = "CQoLDA"
    };

    CompleteAgentKeyRegistration.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.Nickname.ShouldBeNull();
    return Task.CompletedTask;
  }
}
