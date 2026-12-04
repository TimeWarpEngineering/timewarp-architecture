#region Purpose
// Round-trip tests for the identity feature contract CompleteAgentTokenIssuance_Command: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class CompleteAgentTokenIssuance_Command_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CompleteAgentTokenIssuance_Command_Should>();

  public static Task SerializeAndDeserialize_Scopes_List()
  {
    CompleteAgentTokenIssuance.Command command = new()
    {
      KeyId = "a1b2c3",
      Challenge = "BQYHCA",
      Signature = "CQoLDA",
      Scopes = [AgentScopes.IdentityRead, AgentScopes.DemoInvoke]
    };

    CompleteAgentTokenIssuance.Command parsedCommand = ContractSerialization.RoundTrip(command);

    parsedCommand.KeyId.ShouldBe(command.KeyId);
    parsedCommand.Challenge.ShouldBe(command.Challenge);
    parsedCommand.Signature.ShouldBe(command.Signature);
    parsedCommand.Scopes.ShouldBe(command.Scopes);
    return Task.CompletedTask;
  }
}
