#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/api/projects/api-contracts/api-contracts.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:package FluentValidation
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0007;IDE0008;IDE0161;IDE0021;IDE0058;IDE0211

#region Purpose
// In-proc api-server host: proves agent-token scheme + identity:read policy, insufficient-scope
// 403, and response JSON uses PascalCase enum names (not integers) via CommonServerModule HttpJson.
// Run: dotnet run source/container-apps/api/features/agent-bearer-sample/get-agent-bearer-identity/get-agent-bearer-identity-tests.cs
#endregion

#region Design
// Tokens are minted into THIS host's IAgentTokenStore (not via web's issuance ceremony): in-memory
// stores are process-local, so web-issued tokens would not validate here without a shared store.
// C-create: one HostGraph per class (CreateApiAsync). Isolated HttpClient per call so Authorization
// headers never leak across tests.
// Ok_With_String_Enums_Given_Valid_IdentityRead_Token: FastEndpoints must honor
// HttpJsonOptions string enums.
// SeedPrincipalAndIssueToken: Provisional → Keyed (matches web registration outcome)
// SeedPrincipalAndIssueToken: No credential row is seeded on this host — the fresh CredentialId
// only rides on the grant.
// CreateIsolatedClient: Mirror TestServerApplication's loopback cert bypass so isolated clients
// work in CI. Handler is owned by HttpClient (disposeHandler: true default) — CA2000 suppressed in
// preamble.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentBearerSamples
{

  using System.Net;
  using System.Net.Http.Headers;
  using System.Text.Json;
  using Microsoft.Extensions.DependencyInjection;
  using Shouldly;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.AgentBearerSamples.GetAgentBearerIdentity;

  [TestTag("Integration")]
  internal class GetAgentBearerIdentityEndpoint_Given_
  {
    private static HostGraph? HostGraph;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetAgentBearerIdentityEndpoint_Given_>();

    public static async Task SetupOnce()
    {
      HostGraph = await HostGraphFactory.CreateApiAsync();
    }

    public static async Task CleanUpOnce()
    {
      if (HostGraph is not null)
      {
        await HostGraph.DisposeAsync();
        HostGraph = null;
      }
    }

    public static async Task Ok_With_String_Enums_Given_Valid_IdentityRead_Token()
    {
      (string accessToken, AgentKeyPair agentKeyPair) = await SeedPrincipalAndIssueToken([AgentScopes.IdentityRead]);
      using HttpClient httpClient = CreateIsolatedClient(accessToken, agentKeyPair);
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(Query.RouteTemplate);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string json = await httpResponseMessage.Content.ReadAsStringAsync();
      json.ShouldContain("\"principalKind\":\"Agent\"");
      json.ShouldContain("\"trustTier\":\"Keyed\"");
      json.ShouldNotContain("\"principalKind\":2");
      json.ShouldNotContain("\"trustTier\":2");

      Response? parsedResponse = JsonSerializer.Deserialize<Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.PrincipalKind.ShouldBe(PrincipalKind.Agent);
      parsedResponse.TrustTier.ShouldBe(TrustTier.Keyed);
      parsedResponse.Scopes.ShouldContain(AgentScopes.IdentityRead);
    }

    public static async Task Unauthorized_Given_No_Header()
    {
      using HttpClient httpClient = CreateIsolatedClient(accessToken: null);
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(Query.RouteTemplate);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
      httpResponseMessage.Headers.GetValues("WWW-Authenticate").Single().ShouldBe("Bearer");
      httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    public static async Task Unauthorized_InvalidToken_Given_Garbage_Bearer()
    {
      using HttpClient httpClient = CreateIsolatedClient("not-a-real-token");
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(Query.RouteTemplate);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
      httpResponseMessage.Headers.GetValues("WWW-Authenticate").Single().ShouldBe("Bearer error=\"invalid_token\"");
    }

    public static async Task Forbidden_InsufficientScope_Given_DemoInvoke_Only_Token()
    {
      (string accessToken, AgentKeyPair agentKeyPair) = await SeedPrincipalAndIssueToken([AgentScopes.DemoInvoke]);
      using HttpClient httpClient = CreateIsolatedClient(accessToken, agentKeyPair);
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(Query.RouteTemplate);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      httpResponseMessage.Headers.GetValues("WWW-Authenticate").Single().ShouldBe("Bearer error=\"insufficient_scope\"");
    }

    private static async Task<(string AccessToken, AgentKeyPair AgentKeyPair)> SeedPrincipalAndIssueToken(IReadOnlyCollection<string> scopes)
    {
      IServiceProvider serviceProvider = HostGraph!.ApiTestServerApplication!.WebApplicationHost.ServiceProvider;
      IPrincipalStore principalStore = serviceProvider.GetRequiredService<IPrincipalStore>();
      IAgentTokenStore agentTokenStore = serviceProvider.GetRequiredService<IAgentTokenStore>();

      Principal principal = Principal.Create(PrincipalKind.Agent);
      principal.RecordCredentialAttached();
      await principalStore.AddPrincipalAsync(principal);

      AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
      string accessToken = agentTokenStore.Issue(
        principal.Id,
        CredentialId.New(),
        scopes,
        TimeSpan.FromMinutes(15),
        agentKeyPair.PublicEcP256Jwk.Thumbprint);
      return (accessToken, agentKeyPair);
    }

    private static HttpClient CreateIsolatedClient(string? accessToken, AgentKeyPair? agentKeyPair = null)
    {
      HttpClientHandler httpClientHandler = new()
      {
        ServerCertificateCustomValidationCallback = (httpRequestMessage, _, _, sslPolicyErrors) =>
          sslPolicyErrors == System.Net.Security.SslPolicyErrors.None || httpRequestMessage.RequestUri?.IsLoopback == true
      };
      HttpMessageHandler httpMessageHandler = accessToken is not null && agentKeyPair is not null
        ? new DPoPDelegatingHandler(agentKeyPair, accessToken, httpClientHandler, ownsAgentKeyPair: true)
        : httpClientHandler;
      HttpClient httpClient = new(httpMessageHandler) { BaseAddress = HostGraph!.ApiTestServerApplication!.HttpClient.BaseAddress };
      if (accessToken is not null)
      {
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
      }

      return httpClient;
    }
  }
}
