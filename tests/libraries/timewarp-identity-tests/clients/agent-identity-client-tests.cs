#region Purpose
// Wire tests for AgentIdentityClient against a scripted HttpMessageHandler: the routes it posts,
// the JSON field names it sends, signatures over the challenge it received, and its error surface.
#endregion

#region Design
// The scripted handler answers each route with a canned body and records every request, so these
// tests pin the client's side of the wire without a server. The server's side is the round trip in
// web-server-integration-tests (agent-identity-client-round-trip-tests.cs).
// Register_sends_nickname_not_label: the server reads nickname and drops an unknown label field
// without an error, so the field name is checked in the raw JSON.
#endregion

namespace AgentIdentityClient_;

internal class Wire
{

  private const string RegisterChallenge = "cmVnaXN0ZXItY2hhbGxlbmdl";
  private const string TokenChallenge = "dG9rZW4tY2hhbGxlbmdl";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Wire>();

  public static async Task Register_posts_options_then_signed_complete()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    using ScriptedHttpMessageHandler scriptedHttpMessageHandler = new();
    scriptedHttpMessageHandler.Reply(AgentIdentityClient.RegisterOptionsRoute, HttpStatusCode.OK, $$"""{"challenge":"{{RegisterChallenge}}"}""");
    scriptedHttpMessageHandler.Reply(AgentIdentityClient.RegisterRoute, HttpStatusCode.OK, $$"""{"principalId":"p-1","keyId":"{{agentKeyPair.KeyId}}"}""");
    using HttpClient httpClient = scriptedHttpMessageHandler.CreateHttpClient();

    AgentKeyRegistration agentKeyRegistration = await new AgentIdentityClient(httpClient).RegisterAsync(agentKeyPair, nickname: "worker-1");

    agentKeyRegistration.PrincipalId.ShouldBe("p-1");
    agentKeyRegistration.KeyId.ShouldBe(agentKeyPair.KeyId);
    scriptedHttpMessageHandler.Requests.Select(request => request.Path).ShouldBe(["/api/identity/agent/register/options", "/api/identity/agent/register"]);
    scriptedHttpMessageHandler.Requests[0].Body.ShouldBe("{}");

    using JsonDocument jsonDocument = JsonDocument.Parse(scriptedHttpMessageHandler.Requests[1].Body);
    JsonElement root = jsonDocument.RootElement;
    root.GetProperty("publicKey").GetString().ShouldBe(agentKeyPair.PublicKey);
    root.GetProperty("challenge").GetString().ShouldBe(RegisterChallenge);
    byte[] signature = Base64Url.DecodeFromChars(root.GetProperty("signature").GetString());
    AgentKeyProof.Verify(
        AgentKeyCeremonyType.Registration,
        agentKeyPair.ExportSubjectPublicKeyInfo(),
        Base64Url.DecodeFromChars(RegisterChallenge),
        signature)
      .IsValid.ShouldBeTrue();
  }

  public static async Task Register_sends_nickname_not_label()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    using ScriptedHttpMessageHandler scriptedHttpMessageHandler = RegisterScript(agentKeyPair);
    using HttpClient httpClient = scriptedHttpMessageHandler.CreateHttpClient();

    await new AgentIdentityClient(httpClient).RegisterAsync(agentKeyPair, nickname: "worker-1");

    string body = scriptedHttpMessageHandler.Requests[1].Body;
    body.ShouldContain("\"nickname\":\"worker-1\"");
    body.ShouldNotContain("label");
  }

  public static async Task Register_omits_nickname_when_none_given()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    using ScriptedHttpMessageHandler scriptedHttpMessageHandler = RegisterScript(agentKeyPair);
    using HttpClient httpClient = scriptedHttpMessageHandler.CreateHttpClient();

    await new AgentIdentityClient(httpClient).RegisterAsync(agentKeyPair);

    scriptedHttpMessageHandler.Requests[1].Body.ShouldNotContain("nickname");
  }

  public static async Task Token_sends_key_id_scopes_and_token_signature()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    using ScriptedHttpMessageHandler scriptedHttpMessageHandler = new();
    scriptedHttpMessageHandler.Reply(AgentIdentityClient.TokenOptionsRoute, HttpStatusCode.OK, $$"""{"challenge":"{{TokenChallenge}}"}""");
    scriptedHttpMessageHandler.Reply(
      AgentIdentityClient.TokenRoute,
      HttpStatusCode.OK,
      """{"accessToken":"secret-bearer-value","tokenType":"Bearer","expiresInSeconds":900,"scopes":["identity:read","demo:invoke"],"principalId":"p-1"}""");
    using HttpClient httpClient = scriptedHttpMessageHandler.CreateHttpClient();

    AgentAccessToken agentAccessToken =
      await new AgentIdentityClient(httpClient).IssueTokenAsync(agentKeyPair, [AgentScopes.IdentityRead, AgentScopes.DemoInvoke]);

    agentAccessToken.AccessToken.ShouldBe("secret-bearer-value");
    agentAccessToken.TokenType.ShouldBe("Bearer");
    agentAccessToken.ExpiresInSeconds.ShouldBe(900);
    agentAccessToken.Scopes.ShouldBe([AgentScopes.IdentityRead, AgentScopes.DemoInvoke]);
    agentAccessToken.PrincipalId.ShouldBe("p-1");
    $"{agentAccessToken}".ShouldNotContain("secret-bearer-value");

    using JsonDocument jsonDocument = JsonDocument.Parse(scriptedHttpMessageHandler.Requests[1].Body);
    JsonElement root = jsonDocument.RootElement;
    root.GetProperty("keyId").GetString().ShouldBe(agentKeyPair.KeyId);
    root.GetProperty("challenge").GetString().ShouldBe(TokenChallenge);
    root.GetProperty("scopes").EnumerateArray().Select(scope => scope.GetString()).ShouldBe([AgentScopes.IdentityRead, AgentScopes.DemoInvoke]);
    byte[] signature = Base64Url.DecodeFromChars(root.GetProperty("signature").GetString());
    AgentKeyProof.Verify(
        AgentKeyCeremonyType.TokenIssuance,
        agentKeyPair.ExportSubjectPublicKeyInfo(),
        Base64Url.DecodeFromChars(TokenChallenge),
        signature)
      .IsValid.ShouldBeTrue();
  }

  public static async Task Error_status_throws_with_status_and_problem_body()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    using ScriptedHttpMessageHandler scriptedHttpMessageHandler = new();
    scriptedHttpMessageHandler.Reply(AgentIdentityClient.TokenOptionsRoute, HttpStatusCode.OK, $$"""{"challenge":"{{TokenChallenge}}"}""");
    scriptedHttpMessageHandler.Reply(AgentIdentityClient.TokenRoute, HttpStatusCode.Forbidden, """{"title":"Scope not approved"}""");
    using HttpClient httpClient = scriptedHttpMessageHandler.CreateHttpClient();

    AgentIdentityRequestException agentIdentityRequestException = await Should.ThrowAsync<AgentIdentityRequestException>(
      () => new AgentIdentityClient(httpClient).IssueTokenAsync(agentKeyPair, [AgentScopes.CredentialManage]));

    agentIdentityRequestException.StatusCode.ShouldBe(403);
    agentIdentityRequestException.Route.ShouldBe(AgentIdentityClient.TokenRoute);
    agentIdentityRequestException.ResponseBody.ShouldBe("""{"title":"Scope not approved"}""");
  }

  public static async Task Empty_scopes_throw_before_any_request()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    using ScriptedHttpMessageHandler scriptedHttpMessageHandler = new();
    using HttpClient httpClient = scriptedHttpMessageHandler.CreateHttpClient();

    await Should.ThrowAsync<ArgumentException>(() => new AgentIdentityClient(httpClient).IssueTokenAsync(agentKeyPair, []));
    scriptedHttpMessageHandler.Requests.ShouldBeEmpty();
  }

  private static ScriptedHttpMessageHandler RegisterScript(AgentKeyPair agentKeyPair)
  {
    ScriptedHttpMessageHandler scriptedHttpMessageHandler = new();
    scriptedHttpMessageHandler.Reply(AgentIdentityClient.RegisterOptionsRoute, HttpStatusCode.OK, $$"""{"challenge":"{{RegisterChallenge}}"}""");
    scriptedHttpMessageHandler.Reply(AgentIdentityClient.RegisterRoute, HttpStatusCode.OK, $$"""{"principalId":"p-1","keyId":"{{agentKeyPair.KeyId}}"}""");
    return scriptedHttpMessageHandler;
  }
}

internal sealed class ScriptedHttpMessageHandler : HttpMessageHandler
{
  private readonly Dictionary<string, (HttpStatusCode HttpStatusCode, string Body)> Replies = new(StringComparer.Ordinal);

  public List<(string Path, string Body)> Requests { get; } = [];

  public void Reply(string route, HttpStatusCode httpStatusCode, string body) => Replies["/" + route] = (httpStatusCode, body);

  public HttpClient CreateHttpClient() => new(this, disposeHandler: false) { BaseAddress = new Uri("https://identity.example/") };

  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    string path = request.RequestUri!.AbsolutePath;
    string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
    Requests.Add((path, body));

    (HttpStatusCode httpStatusCode, string replyBody) = Replies.TryGetValue(path, out (HttpStatusCode, string) reply)
      ? reply
      : (HttpStatusCode.NotFound, string.Empty);
    return new HttpResponseMessage(httpStatusCode) { Content = new StringContent(replyBody, Encoding.UTF8, "application/json") };
  }
}
