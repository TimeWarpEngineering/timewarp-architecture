#region Purpose
// Round-trip tests for the identity feature contract CompleteAgentTokenIssuance_Response: the wire shape where serialization can actually diverge.
#endregion

namespace IdentityContracts_;

internal class CompleteAgentTokenIssuance_Response_Should
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CompleteAgentTokenIssuance_Response_Should>();

  public static Task SerializeAndDeserialize_Via_Constructor()
  {
    CompleteAgentTokenIssuance.Response response = new
    (
      accessToken: "opaque-token-value",
      expiresInSeconds: 900,
      scopes: [AgentScopes.IdentityRead],
      principalId: PrincipalId.New()
    );

    CompleteAgentTokenIssuance.Response parsedResponse = ContractSerialization.RoundTrip(response);

    parsedResponse.AccessToken.ShouldBe(response.AccessToken);
    parsedResponse.TokenType.ShouldBe("Bearer");
    parsedResponse.ExpiresInSeconds.ShouldBe(900);
    parsedResponse.Scopes.ShouldBe(response.Scopes);
    parsedResponse.PrincipalId.ShouldBe(response.PrincipalId);
    return Task.CompletedTask;
  }
}
