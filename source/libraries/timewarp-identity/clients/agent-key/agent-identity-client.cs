#region Purpose
// HTTP client for the agent-key ceremony: registers an agent key and issues a scoped bearer token.
#endregion

#region Design
// Each ceremony is two POSTs: start (the server mints a one-time challenge) and complete (the agent
// returns the signed challenge). RegisterAsync and IssueTokenAsync run both steps, so a caller never
// handles a challenge or a signature.
// The caller owns the HttpClient and its BaseAddress (the identity host origin). This type neither
// creates nor disposes it, so a host can pass an IHttpClientFactory client or a test server client.
// Routes are relative (no leading slash) so a BaseAddress with a path prefix still resolves. They
// copy the ApiRoute values on the server contracts; the round-trip test in
// web-server-integration-tests fails when they drift.
// A non-success status throws AgentIdentityRequestException with the status and the raw body
// (problem details). Nothing is retried: each challenge is one-time, so a retry is a new ceremony.
// Start requests send "{}" because some hosts reject an empty application/json body.
// IssueTokenAsync defaults keyId to AgentKeyPair.KeyId, which equals the server-computed key id.
// Wire JSON goes through AgentIdentityWireJsonContext (source-generated), so a host with
// reflection-based serialization disabled, such as the agent-identity CLI runfile, can run it.
#endregion

namespace TimeWarp.Identity;

public sealed class AgentIdentityClient
{
  public const string RegisterOptionsRoute = "api/identity/agent/register/options";
  public const string RegisterRoute = "api/identity/agent/register";
  public const string TokenOptionsRoute = "api/identity/agent/token/options";
  public const string TokenRoute = "api/identity/agent/token";

  private static readonly JsonSerializerOptions WireJsonSerializerOptions = AgentIdentityWireJsonContext.Default.Options;

  private readonly HttpClient HttpClient;

  public AgentIdentityClient(HttpClient httpClient)
  {
    ArgumentNullException.ThrowIfNull(httpClient);
    HttpClient = httpClient;
  }

  public async Task<AgentKeyRegistration> RegisterAsync(
    AgentKeyPair agentKeyPair,
    string? nickname = null,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(agentKeyPair);

    AgentChallengeWire agentChallengeWire = await PostAsync<AgentChallengeWire>(RegisterOptionsRoute, null, cancellationToken).ConfigureAwait(false);
    byte[] signature = agentKeyPair.Sign(AgentKeyCeremonyType.Registration, DecodeChallenge(RegisterOptionsRoute, agentChallengeWire));

    var agentRegisterRequestWire = new AgentRegisterRequestWire
    {
      PublicKey = agentKeyPair.PublicKey,
      Challenge = agentChallengeWire.Challenge,
      Signature = Base64Url.EncodeToString(signature),
      Nickname = string.IsNullOrWhiteSpace(nickname) ? null : nickname
    };

    AgentRegisterResponseWire agentRegisterResponseWire =
      await PostAsync<AgentRegisterResponseWire>(RegisterRoute, agentRegisterRequestWire, cancellationToken).ConfigureAwait(false);
    return new AgentKeyRegistration(agentRegisterResponseWire.PrincipalId, agentRegisterResponseWire.KeyId);
  }

  public async Task<AgentAccessToken> IssueTokenAsync(
    AgentKeyPair agentKeyPair,
    IEnumerable<string> scopes,
    string? keyId = null,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(agentKeyPair);
    ArgumentNullException.ThrowIfNull(scopes);

    List<string> scopeList = [.. scopes];
    if (scopeList.Count == 0)
    {
      throw new ArgumentException("Request at least one scope.", nameof(scopes));
    }

    AgentChallengeWire agentChallengeWire = await PostAsync<AgentChallengeWire>(TokenOptionsRoute, null, cancellationToken).ConfigureAwait(false);
    byte[] signature = agentKeyPair.Sign(AgentKeyCeremonyType.TokenIssuance, DecodeChallenge(TokenOptionsRoute, agentChallengeWire));

    var agentTokenRequestWire = new AgentTokenRequestWire
    {
      KeyId = string.IsNullOrWhiteSpace(keyId) ? agentKeyPair.KeyId : keyId,
      Challenge = agentChallengeWire.Challenge,
      Signature = Base64Url.EncodeToString(signature),
      Scopes = scopeList
    };

    AgentTokenResponseWire agentTokenResponseWire =
      await PostAsync<AgentTokenResponseWire>(TokenRoute, agentTokenRequestWire, cancellationToken).ConfigureAwait(false);
    return new AgentAccessToken(
      agentTokenResponseWire.AccessToken,
      agentTokenResponseWire.TokenType,
      agentTokenResponseWire.ExpiresInSeconds,
      agentTokenResponseWire.Scopes,
      agentTokenResponseWire.PrincipalId);
  }

  private static byte[] DecodeChallenge(string route, AgentChallengeWire agentChallengeWire)
  {
    try
    {
      return Base64Url.DecodeFromChars(agentChallengeWire.Challenge);
    }
    catch (FormatException formatException)
    {
      throw new AgentIdentityRequestException($"POST {route} returned a challenge that is not base64url.", formatException);
    }
  }

  private async Task<TResponse> PostAsync<TResponse>(string route, object? body, CancellationToken cancellationToken)
    where TResponse : class
  {
    string json = body is null ? "{}" : JsonSerializer.Serialize(body, body.GetType(), WireJsonSerializerOptions);
    using var stringContent = new StringContent(json, Encoding.UTF8, "application/json");
    using HttpResponseMessage httpResponseMessage =
      await HttpClient.PostAsync(new Uri(route, UriKind.Relative), stringContent, cancellationToken).ConfigureAwait(false);
    string responseBody = await httpResponseMessage.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

    if (!httpResponseMessage.IsSuccessStatusCode)
    {
      throw new AgentIdentityRequestException(route, (int)httpResponseMessage.StatusCode, responseBody);
    }

    TResponse? response = null;
    try
    {
      response = JsonSerializer.Deserialize<TResponse>(responseBody, WireJsonSerializerOptions);
    }
    catch (JsonException)
    {
      response = null;
    }

    return response ?? throw new AgentIdentityRequestException(route, null, responseBody);
  }
}
