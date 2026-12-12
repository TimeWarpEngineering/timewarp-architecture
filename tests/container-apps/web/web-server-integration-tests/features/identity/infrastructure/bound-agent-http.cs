#region Purpose
// HttpClient that sends Authorization: Bearer and a DPoP proof for agent-token integration tests.
#endregion

#region Design
// Isolated clients in this project copy BaseAddress from the test server and use the default
// sockets handler. Wrapping that same handler with DPoPDelegatingHandler is the same transport
// plus one header per request. The handler owns the AgentKeyPair created from
// IntegrationSoftwareAgentKey so callers can dispose only the HttpClient.
#endregion

namespace TimeWarp.Architecture.Web.Server.Integration.Tests.Features.Identity.Infrastructure;

internal static class BoundAgentHttp
{
  public static HttpClient Create(Uri? baseAddressUri, string accessToken, IntegrationSoftwareAgentKey integrationSoftwareAgentKey)
  {
    ArgumentNullException.ThrowIfNull(integrationSoftwareAgentKey);
    ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

    var dPoPDelegatingHandler = new DPoPDelegatingHandler(
      integrationSoftwareAgentKey.ToAgentKeyPair(),
      accessToken,
      new HttpClientHandler(),
      ownsAgentKeyPair: true);
    HttpClient httpClient = new(dPoPDelegatingHandler) { BaseAddress = baseAddressUri };
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    return httpClient;
  }

  public static HttpClient Create(Uri? baseAddressUri, string accessToken, AgentKeyPair agentKeyPair)
  {
    ArgumentNullException.ThrowIfNull(agentKeyPair);
    ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

    var dPoPDelegatingHandler = new DPoPDelegatingHandler(agentKeyPair, accessToken, new HttpClientHandler());
    HttpClient httpClient = new(dPoPDelegatingHandler) { BaseAddress = baseAddressUri };
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    return httpClient;
  }

  public static void AddProof(HttpRequestMessage httpRequestMessage, Uri baseAddressUri, string accessToken, IntegrationSoftwareAgentKey integrationSoftwareAgentKey)
  {
    ArgumentNullException.ThrowIfNull(httpRequestMessage);
    ArgumentNullException.ThrowIfNull(httpRequestMessage.RequestUri);
    ArgumentNullException.ThrowIfNull(integrationSoftwareAgentKey);

    Uri requestUri = httpRequestMessage.RequestUri.IsAbsoluteUri
      ? httpRequestMessage.RequestUri
      : new Uri(baseAddressUri, httpRequestMessage.RequestUri);
    using AgentKeyPair agentKeyPair = integrationSoftwareAgentKey.ToAgentKeyPair();
    string proof = DPoPProof.Create(agentKeyPair, httpRequestMessage.Method.Method, DPoPProof.Htu(requestUri), accessToken);
    httpRequestMessage.Headers.Remove(DPoPProof.HeaderName);
    httpRequestMessage.Headers.TryAddWithoutValidation(DPoPProof.HeaderName, proof);
  }
}
