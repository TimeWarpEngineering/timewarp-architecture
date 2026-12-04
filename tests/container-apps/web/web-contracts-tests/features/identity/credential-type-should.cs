#region Purpose
// Round-trip tests for the identity feature contract CredentialType: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class CredentialType_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CredentialType_Should>();

  public static Task RoundTrip_Passkey_And_AgentKey_As_Strings()
  {
    string passkeyJson = JsonSerializer.Serialize(CredentialType.Passkey, ContractSerialization.JsonSerializerOptions);
    string agentKeyJson = JsonSerializer.Serialize(CredentialType.AgentKey, ContractSerialization.JsonSerializerOptions);

    passkeyJson.ShouldBe("\"Passkey\"");
    agentKeyJson.ShouldBe("\"AgentKey\"");

    JsonSerializer.Deserialize<CredentialType>(passkeyJson, ContractSerialization.JsonSerializerOptions)
      .ShouldBe(CredentialType.Passkey);
    JsonSerializer.Deserialize<CredentialType>(agentKeyJson, ContractSerialization.JsonSerializerOptions)
      .ShouldBe(CredentialType.AgentKey);
    return Task.CompletedTask;
  }
}
