#region Purpose
// End-to-end tests for the bearer-protected endpoint (GetAgentIdentity,
// policy AgentTokenDefaults.IdentityReadPolicy): proves bearer validation, scope enforcement, and —
// the standing scheme-isolation caution — that a cookie session cannot reach it.
#endregion

#region Design
// Each test builds its own isolated HttpClient (never relies on WebTestServerApplication.HttpClient's
// shared ambient cookie jar/headers — same isolation posture as
// Passkey_Registration_Tests.cs and Passkey_Authentication_Tests.cs) so
// Authorization/Cookie headers set by one test can never leak into another sharing this class's
// fixture (one SetupOnce WebTestServerApplication per class).
// The forwarded-origin cases send X-Forwarded-Proto/-Host the way the YARP ingress does: a proof
// signed for the public URL passes, and one signed for the internal hop fails. The DPoP case sends
// "Authorization: DPoP <token>" (RFC 9449 §7.1), which the handler accepts beside Bearer.
#endregion

namespace AgentProtectedEndpoint_;

using CompleteAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.CompleteAgentKeyRegistration;
using CompleteAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.CompleteAgentTokenIssuance;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetAgentIdentity = TimeWarp.Architecture.Features.Identity.GetAgentIdentity;
using StartAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.StartAgentKeyRegistration;
using StartAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.StartAgentTokenIssuance;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;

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

  public static async Task Ok_Given_Valid_IdentityRead_Token()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string accessToken = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.IdentityRead]);

    HttpResponseMessage httpResponseMessage = await GetAgentMeWithBearer(accessToken, integrationSoftwareAgentKey);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain("\"principalKind\":\"Agent\"");
    json.ShouldContain("\"trustTier\":\"Keyed\"");
    json.ShouldNotContain("\"principalKind\":2");
    json.ShouldNotContain("\"trustTier\":2");
    GetAgentIdentity.Response? parsedResponse = JsonSerializer.Deserialize<GetAgentIdentity.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
    parsedResponse.ShouldNotBeNull();
    parsedResponse.PrincipalKind.ShouldBe(PrincipalKind.Agent);
    parsedResponse.TrustTier.ShouldBe(TrustTier.Keyed);
    parsedResponse.Scopes.ShouldContain(AgentScopes.IdentityRead);

    using IServiceScope serviceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateScope();
    AccountLockService accountLockService = serviceScope.ServiceProvider.GetRequiredService<AccountLockService>();
    (await accountLockService.SetFromSyncAsync(parsedResponse.PrincipalId, true, "Directory")).ShouldBeNull();
    (await GetAgentMeWithBearer(accessToken, integrationSoftwareAgentKey)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    (await accountLockService.SetFromSyncAsync(parsedResponse.PrincipalId, false, "Directory")).ShouldBeNull();
    (await GetAgentMeWithBearer(accessToken, integrationSoftwareAgentKey)).StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  public static async Task Unauthorized_Given_No_Header()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(GetAgentIdentity.Query.RouteTemplate);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    httpResponseMessage.Headers.GetValues("WWW-Authenticate").Single().ShouldBe("Bearer");
    httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
  }

  public static async Task Unauthorized_InvalidToken_Given_Garbage_Bearer()
  {
    HttpResponseMessage httpResponseMessage = await GetAgentMeWithBearer("not-a-real-token");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    httpResponseMessage.Headers.GetValues("WWW-Authenticate").Single().ShouldBe("Bearer error=\"invalid_token\"");
  }

  public static async Task Forbidden_InsufficientScope_Given_DemoInvoke_Only_Token()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string accessToken = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.DemoInvoke]);

    HttpResponseMessage httpResponseMessage = await GetAgentMeWithBearer(accessToken, integrationSoftwareAgentKey);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    httpResponseMessage.Headers.GetValues("WWW-Authenticate").Single().ShouldBe("Bearer error=\"insufficient_scope\"");
  }

  public static async Task Unauthorized_Given_CookieSession_Only_No_Bearer()
  {
    var integrationSoftwareAuthenticator = new IntegrationSoftwareAuthenticator();

    OneOf<StartPasskeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartPasskeyRegistration.Response>(new StartPasskeyRegistration.Command(), CancellationToken.None);
    byte[] challenge = ReadWebAuthnChallenge(start.AsT0.OptionsJson);
    string origin = WebTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);

    byte[] authenticatorData = integrationSoftwareAuthenticator.BuildAuthenticatorData("localhost", includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(authenticatorData);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, origin);

    var registerCommand = new CompletePasskeyRegistration.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AttestationObject = Base64Url.EncodeToString(attestationObject)
    };

    var testApiService = new TestApiService(WebTestServerApplication.HttpClient, ContractSerializationDefaults.JsonSerializerOptions);
    HttpResponseMessage registerHttpResponseMessage = await testApiService.GetHttpResponseMessage(registerCommand, CancellationToken.None);
    registerHttpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    string? sessionCookie = setCookieValues!.FirstOrDefault(value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    sessionCookie.ShouldNotBeNull("Expected the passkey registration to issue an identity-session cookie.");

    using HttpClient isolatedHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    isolatedHttpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie.Split(';')[0]);

    HttpResponseMessage httpResponseMessage = await isolatedHttpClient.GetAsync(GetAgentIdentity.Query.RouteTemplate);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Unauthorized_Given_Bound_Token_Without_Dpop()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string accessToken = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.IdentityRead]);

    HttpResponseMessage httpResponseMessage = await GetAgentMeWithBearer(accessToken);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    httpResponseMessage.Headers.GetValues("WWW-Authenticate").Single().ShouldBe(DPoPProof.WwwAuthenticateInvalidProof);
  }

  public static async Task Unauthorized_Given_Dpop_From_Another_Key()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string accessToken = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.IdentityRead]);
    var otherIntegrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();

    HttpResponseMessage httpResponseMessage = await GetAgentMeWithBearer(accessToken, otherIntegrationSoftwareAgentKey);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    httpResponseMessage.Headers.GetValues("WWW-Authenticate").Single().ShouldBe(DPoPProof.WwwAuthenticateInvalidProof);
  }

  public static async Task Unauthorized_Given_Replayed_Dpop()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string accessToken = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.IdentityRead]);
    using AgentKeyPair agentKeyPair = integrationSoftwareAgentKey.ToAgentKeyPair();
    Uri baseAddressUri = WebTestServerApplication.HttpClient.BaseAddress!;
    Uri requestUri = new(baseAddressUri, GetAgentIdentity.Query.RouteTemplate);
    string proof = DPoPProof.Create(agentKeyPair, "GET", DPoPProof.Htu(requestUri), accessToken, jti: "replay-jti");

    using HttpClient httpClient = new() { BaseAddress = baseAddressUri };
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    using HttpRequestMessage firstHttpRequestMessage = new(HttpMethod.Get, GetAgentIdentity.Query.RouteTemplate);
    firstHttpRequestMessage.Headers.TryAddWithoutValidation(DPoPProof.HeaderName, proof);
    using HttpRequestMessage secondHttpRequestMessage = new(HttpMethod.Get, GetAgentIdentity.Query.RouteTemplate);
    secondHttpRequestMessage.Headers.TryAddWithoutValidation(DPoPProof.HeaderName, proof);

    (await httpClient.SendAsync(firstHttpRequestMessage)).StatusCode.ShouldBe(HttpStatusCode.OK);
    HttpResponseMessage replayHttpResponseMessage = await httpClient.SendAsync(secondHttpRequestMessage);
    replayHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    replayHttpResponseMessage.Headers.GetValues("WWW-Authenticate").Single().ShouldBe(DPoPProof.WwwAuthenticateInvalidProof);
  }

  public static async Task Ok_Given_Dpop_Authorization_Scheme()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string accessToken = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.IdentityRead]);
    Uri requestUri = new(WebTestServerApplication.HttpClient.BaseAddress!, GetAgentIdentity.Query.RouteTemplate);

    HttpResponseMessage httpResponseMessage = await SendSignedAgentMe(
      accessToken,
      integrationSoftwareAgentKey,
      requestUri,
      DPoPProof.AuthorizationScheme,
      forwardedProto: null,
      forwardedHost: null);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  public static async Task Ok_Given_Dpop_Signed_For_Forwarded_Public_Origin()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string accessToken = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.IdentityRead]);
    Uri publicRequestUri = new(new Uri("https://app.example.test"), GetAgentIdentity.Query.RouteTemplate);

    HttpResponseMessage httpResponseMessage = await SendSignedAgentMe(
      accessToken,
      integrationSoftwareAgentKey,
      publicRequestUri,
      "Bearer",
      forwardedProto: "https",
      forwardedHost: "app.example.test");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  public static async Task Unauthorized_Given_Dpop_Signed_For_Internal_Hop_Behind_Forwarded_Origin()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    string accessToken = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.IdentityRead]);
    Uri internalRequestUri = new(WebTestServerApplication.HttpClient.BaseAddress!, GetAgentIdentity.Query.RouteTemplate);

    HttpResponseMessage httpResponseMessage = await SendSignedAgentMe(
      accessToken,
      integrationSoftwareAgentKey,
      internalRequestUri,
      "Bearer",
      forwardedProto: "https",
      forwardedHost: "app.example.test");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    httpResponseMessage.Headers.GetValues("WWW-Authenticate").Single().ShouldBe(DPoPProof.WwwAuthenticateInvalidProof);
  }

  private static async Task<HttpResponseMessage> SendSignedAgentMe(
    string accessToken,
    IntegrationSoftwareAgentKey integrationSoftwareAgentKey,
    Uri signedRequestUri,
    string authorizationScheme,
    string? forwardedProto,
    string? forwardedHost)
  {
    using AgentKeyPair agentKeyPair = integrationSoftwareAgentKey.ToAgentKeyPair();
    string proof = DPoPProof.Create(agentKeyPair, "GET", DPoPProof.Htu(signedRequestUri), accessToken);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, GetAgentIdentity.Query.RouteTemplate);
    httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue(authorizationScheme, accessToken);
    httpRequestMessage.Headers.TryAddWithoutValidation(DPoPProof.HeaderName, proof);
    if (forwardedProto is not null)
    {
      httpRequestMessage.Headers.TryAddWithoutValidation("X-Forwarded-Proto", forwardedProto);
    }

    if (forwardedHost is not null)
    {
      httpRequestMessage.Headers.TryAddWithoutValidation("X-Forwarded-Host", forwardedHost);
    }

    return await httpClient.SendAsync(httpRequestMessage);
  }

  private static async Task<string> RegisterAndIssueToken(IntegrationSoftwareAgentKey integrationSoftwareAgentKey, List<string> scopes)
  {
    OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerStart =
      await WebTestServerApplication.GetResponse<StartAgentKeyRegistration.Response>(new StartAgentKeyRegistration.Command(), CancellationToken.None);
    byte[] registerChallenge = Base64Url.DecodeFromChars(registerStart.AsT0.Challenge);
    byte[] registerSignature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.Registration, registerChallenge);

    var registerCommand = new CompleteAgentKeyRegistration.Command
    {
      PublicKey = Base64Url.EncodeToString(integrationSoftwareAgentKey.SpkiPublicKey),
      Challenge = Base64Url.EncodeToString(registerChallenge),
      Signature = Base64Url.EncodeToString(registerSignature)
    };

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerResult =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(registerCommand, CancellationToken.None);
    registerResult.IsT0.ShouldBeTrue("Registration setup should succeed.");

    await AgentScopeApprovals.ApproveAsync(
      WebTestServerApplication.WebApplicationHost.ServiceProvider,
      registerResult.AsT0.PrincipalId,
      scopes);

    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenStart =
      await WebTestServerApplication.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);
    byte[] tokenChallenge = Base64Url.DecodeFromChars(tokenStart.AsT0.Challenge);
    byte[] tokenSignature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, tokenChallenge);

    var tokenCommand = new CompleteAgentTokenIssuance.Command
    {
      KeyId = registerResult.AsT0.KeyId,
      Challenge = Base64Url.EncodeToString(tokenChallenge),
      Signature = Base64Url.EncodeToString(tokenSignature),
      Scopes = scopes
    };

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
    tokenResult.IsT0.ShouldBeTrue("Token issuance setup should succeed.");

    return tokenResult.AsT0.AccessToken;
  }

  private static async Task<HttpResponseMessage> GetAgentMeWithBearer(string accessToken, IntegrationSoftwareAgentKey? integrationSoftwareAgentKey = null)
  {
    if (integrationSoftwareAgentKey is null)
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
      return await httpClient.GetAsync(GetAgentIdentity.Query.RouteTemplate);
    }

    using HttpClient boundHttpClient = BoundAgentHttp.Create(
      WebTestServerApplication.HttpClient.BaseAddress,
      accessToken,
      integrationSoftwareAgentKey);
    return await boundHttpClient.GetAsync(GetAgentIdentity.Query.RouteTemplate);
  }

  private static byte[] ReadWebAuthnChallenge(string optionsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(optionsJson);
    string challengeBase64Url = jsonDocument.RootElement.GetProperty("challenge").GetString()!;
    return Base64Url.DecodeFromChars(challengeBase64Url);
  }

}
