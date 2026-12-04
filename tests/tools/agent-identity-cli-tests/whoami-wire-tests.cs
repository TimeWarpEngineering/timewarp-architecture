namespace CliJson_;

internal class WhoAmI_Wire_Shape
{

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<WhoAmI_Wire_Shape>();

  public static Task Deserializes_string_kind_and_trust_tier()
  {
    var cliJson = new CliJson();
    const string body = """
      {"principalId":"019f6a8b-0000-7000-8000-000000000001","principalKind":"Agent","trustTier":"Keyed","scopes":["identity:read"]}
      """;

    WhoAmIResponse? meWhoAmIResponse = cliJson.Deserialize<WhoAmIResponse>(body);

    meWhoAmIResponse.ShouldNotBeNull();
    meWhoAmIResponse.PrincipalId.ShouldBe("019f6a8b-0000-7000-8000-000000000001");
    meWhoAmIResponse.PrincipalKind.ShouldBe(PrincipalKind.Agent);
    meWhoAmIResponse.TrustTier.ShouldBe(TrustTier.Keyed);
    meWhoAmIResponse.Scopes.ShouldBe(["identity:read"]);
    return Task.CompletedTask;
  }

  public static Task Rejects_numeric_kind()
  {
    var cliJson = new CliJson();
    const string body = """
      {"principalId":"019f6a8b-0000-7000-8000-000000000001","principalKind":2,"trustTier":"Keyed","scopes":["identity:read"]}
      """;

    Should.Throw<JsonException>(() => cliJson.Deserialize<WhoAmIResponse>(body));
    return Task.CompletedTask;
  }
}
