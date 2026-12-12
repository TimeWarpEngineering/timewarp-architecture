#region Purpose
// Round trip for the agent identity client in TimeWarp.Identity: AgentIdentityClient registers a
// fresh AgentKeyPair and then issues a token from the local web server, and the bearer it returns
// reaches a protected endpoint.
#endregion

#region Design
// Drives the server over real HTTP (an HttpClient on the test server's BaseAddress), not the
// contract dispatch the other agent tests use, so the routes, JSON names, and signatures the
// client sends are exactly what the server reads. Each test owns its HttpClient so no header leaks
// between tests that share the class fixture.
// Template-excluded in .template.config/template.json: a generated app pins a published
// TimeWarp.Identity package, which can predate AgentIdentityClient.
// Nickname_Is_Stored_On_The_Credential: the server dropped a field named label without an error, so
// only a stored nickname proves the client sends the field the server reads.
#endregion

namespace AgentIdentityClientRoundTrip_;

using GetAgentIdentity = TimeWarp.Architecture.Features.Identity.GetAgentIdentity;

internal class Returns_
{

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task Bearer_Token_Given_Register_Then_Token()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    var agentIdentityClient = new AgentIdentityClient(httpClient);

    AgentKeyRegistration agentKeyRegistration = await agentIdentityClient.RegisterAsync(agentKeyPair);
    agentKeyRegistration.KeyId.ShouldBe(agentKeyPair.KeyId);
    agentKeyRegistration.PrincipalId.ShouldNotBeNullOrWhiteSpace();

    AgentAccessToken agentAccessToken = await agentIdentityClient.IssueTokenAsync(agentKeyPair, [AgentScopes.IdentityRead]);
    agentAccessToken.AccessToken.ShouldNotBeNullOrWhiteSpace();
    agentAccessToken.TokenType.ShouldBe("Bearer");
    agentAccessToken.ExpiresInSeconds.ShouldBeGreaterThan(0);
    agentAccessToken.Scopes.ShouldBe([AgentScopes.IdentityRead]);
    agentAccessToken.PrincipalId.ShouldBe(agentKeyRegistration.PrincipalId);

    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, GetAgentIdentity.Query.RouteTemplate);
    httpRequestMessage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", agentAccessToken.AccessToken);
    Uri requestUri = new(httpClient.BaseAddress!, GetAgentIdentity.Query.RouteTemplate);
    httpRequestMessage.Headers.TryAddWithoutValidation(
      DPoPProof.HeaderName,
      DPoPProof.Create(agentKeyPair, HttpMethod.Get.Method, DPoPProof.Htu(requestUri), agentAccessToken.AccessToken));
    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain($"\"principalId\":\"{agentKeyRegistration.PrincipalId}\"");
  }

  public static async Task Nickname_Is_Stored_On_The_Credential()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    var agentIdentityClient = new AgentIdentityClient(httpClient);

    AgentKeyRegistration agentKeyRegistration = await agentIdentityClient.RegisterAsync(agentKeyPair, nickname: "round-trip-agent");

    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    PrincipalId principalId = PrincipalId.Parse(agentKeyRegistration.PrincipalId, provider: null);
    Credential credential = (await principalStore.ListCredentialsAsync(principalId)).Single();
    credential.Nickname.ShouldBe("round-trip-agent");
  }

  public static async Task Throws_With_Problem_Details_Given_Unregistered_Key()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    var agentIdentityClient = new AgentIdentityClient(httpClient);

    AgentIdentityRequestException agentIdentityRequestException =
      await Should.ThrowAsync<AgentIdentityRequestException>(() => agentIdentityClient.IssueTokenAsync(agentKeyPair, [AgentScopes.IdentityRead]));

    agentIdentityRequestException.StatusCode.ShouldBe(400);
    agentIdentityRequestException.Route.ShouldBe(AgentIdentityClient.TokenRoute);
    agentIdentityRequestException.ResponseBody.ShouldNotBeNull();
    agentIdentityRequestException.ResponseBody.ShouldContain("Token issuance failed");
  }
}
