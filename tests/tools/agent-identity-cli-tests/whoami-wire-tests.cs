#region Purpose
// WhoAmI JSON deserializes kind and trust tier from their wire strings.
#endregion

namespace CliJson_;

internal class WhoAmI_Wire_Shape
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<WhoAmI_Wire_Shape>();

  public static Task Deserializes_string_kind_and_trust_tier()
  {
    const string body = """
      {"principalId":"019f6a8b-0000-7000-8000-000000000001","principalKind":"Agent","trustTier":"Keyed","scopes":["identity:read"]}
      """;

    WhoAmIResponse? meWhoAmIResponse = CliJson.Deserialize(body, CliJsonContext.Default.WhoAmIResponse);

    meWhoAmIResponse.ShouldNotBeNull();
    meWhoAmIResponse.PrincipalId.ShouldBe("019f6a8b-0000-7000-8000-000000000001");
    meWhoAmIResponse.PrincipalKind.ShouldBe(PrincipalKind.Agent);
    meWhoAmIResponse.TrustTier.ShouldBe(TrustTier.Keyed);
    meWhoAmIResponse.Scopes.ShouldBe(["identity:read"]);
    return Task.CompletedTask;
  }

  public static Task Rejects_numeric_kind()
  {
    const string body = """
      {"principalId":"019f6a8b-0000-7000-8000-000000000001","principalKind":2,"trustTier":"Keyed","scopes":["identity:read"]}
      """;

    Should.Throw<JsonException>(() => CliJson.Deserialize(body, CliJsonContext.Default.WhoAmIResponse));
    return Task.CompletedTask;
  }

  public static Task Serializes_command_json_with_camel_case_names()
  {
    string keyIdJson = CliJson.Serialize
    (
      new KeyIdJson { KeyId = "kid", PublicKey = "pk" },
      CliJsonContext.Default.KeyIdJson
    );
    string registrationJson = CliJson.Serialize
    (
      new RegistrationJson { PrincipalId = "pid", KeyId = "kid" },
      CliJsonContext.Default.RegistrationJson
    );
    string tokenJson = CliJson.Serialize
    (
      new TokenJson
      {
        AccessToken = "tok",
        TokenType = "Bearer",
        ExpiresInSeconds = 60,
        Scopes = ["identity:read"],
        PrincipalId = "pid"
      },
      CliJsonContext.Default.TokenJson
    );

    keyIdJson.ShouldBe("""{"keyId":"kid","publicKey":"pk"}""");
    registrationJson.ShouldBe("""{"principalId":"pid","keyId":"kid"}""");
    tokenJson.ShouldBe("""{"accessToken":"tok","tokenType":"Bearer","expiresInSeconds":60,"scopes":["identity:read"],"principalId":"pid"}""");
    return Task.CompletedTask;
  }
}
