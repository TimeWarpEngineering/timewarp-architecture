#region Purpose
// Round-trip tests for the identity feature contract GetAgentIdentity_Response: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class GetAgentIdentity_Response_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetAgentIdentity_Response_Should>();

  public static Task SerializeAndDeserialize_Via_Constructor()
  {
    GetAgentIdentity.Response response = new
    (
      principalId: PrincipalId.New(),
      principalKind: PrincipalKind.Agent,
      trustTier: TrustTier.Keyed,
      scopes: [AgentScopes.IdentityRead]
    );

    GetAgentIdentity.Response parsedResponse = ContractSerialization.RoundTrip(response);

    parsedResponse.PrincipalId.ShouldBe(response.PrincipalId);
    parsedResponse.PrincipalKind.ShouldBe(PrincipalKind.Agent);
    parsedResponse.TrustTier.ShouldBe(TrustTier.Keyed);
    parsedResponse.Scopes.ShouldBe(response.Scopes);
    return Task.CompletedTask;
  }

  public static Task Serializes_Enums_As_PascalCase_Strings()
  {
    GetAgentIdentity.Response response = new
    (
      principalId: PrincipalId.New(),
      principalKind: PrincipalKind.Agent,
      trustTier: TrustTier.Keyed,
      scopes: [AgentScopes.IdentityRead]
    );

    string json = JsonSerializer.Serialize(response, ContractSerialization.JsonSerializerOptions);

    json.ShouldContain("\"principalKind\":\"Agent\"");
    json.ShouldContain("\"trustTier\":\"Keyed\"");
    json.ShouldNotContain("\"principalKind\":2");
    json.ShouldNotContain("\"trustTier\":2");
    return Task.CompletedTask;
  }

  public static Task Reject_Unknown_Kind_String()
  {
    const string json =
      """{"principalId":"019f6a8b-0000-7000-8000-000000000001","principalKind":"NotAKind","trustTier":"Keyed","scopes":[]}""";

    Should.Throw<JsonException>(() =>
      JsonSerializer.Deserialize<GetAgentIdentity.Response>(json, ContractSerialization.JsonSerializerOptions));
    return Task.CompletedTask;
  }

  public static Task Reject_Integer_Kind()
  {
    const string json =
      """{"principalId":"019f6a8b-0000-7000-8000-000000000001","principalKind":2,"trustTier":"Keyed","scopes":[]}""";

    Should.Throw<JsonException>(() =>
      JsonSerializer.Deserialize<GetAgentIdentity.Response>(json, ContractSerialization.JsonSerializerOptions));
    return Task.CompletedTask;
  }

  public static Task Accepts_Lowercase_Kind_String_Case_Insensitive_Read()
  {
    const string json =
      """{"principalId":"019f6a8b-0000-7000-8000-000000000001","principalKind":"agent","trustTier":"Keyed","scopes":[]}""";

    GetAgentIdentity.Response? parsedResponse =
      JsonSerializer.Deserialize<GetAgentIdentity.Response>(json, ContractSerialization.JsonSerializerOptions);

    parsedResponse.ShouldNotBeNull();
    parsedResponse.PrincipalKind.ShouldBe(PrincipalKind.Agent);
    return Task.CompletedTask;
  }
}
