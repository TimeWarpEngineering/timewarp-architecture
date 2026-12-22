#region Purpose
// Program 104 exit criterion: three CI-safe sunny paths — human passkey onboard, agent
// register→pay→call, voluntary tip — on a real in-proc web host with mock facilitator.
#endregion

#region Design
// Harness (not Playwright): HostGraphFactory C-create Web(+Api) host; IntegrationSoftwareAuthenticator
// stands in for the browser/platform authenticator; IntegrationSoftwareAgentKey stands in for a
// headless agent SDK; MockFacilitatorClient replaces IFacilitatorClient so settle never hits a live
// chain (human asleep). Tip + MeteredCapability surfaces are PostConfigured Enabled with a public
// dead PayTo (test host config layering re-applies Enabled:false from base appsettings otherwise).
// Why not Playwright for the Login CTA: full browser WebAuthn needs a virtual authenticator (CDP)
// or a real hardware/platform key — heavy and flaky in CI. The software authenticator exercises
// the same Start/Complete HTTP ceremonies and cookie middleware the SPA Login path uses, so the
// product story is proven without a browser. Manual Proton Pass smoke remains the human dogfood
// path.
// Pipeline: this suite lives in web-server-integration-tests (already under `dev test` globs).
// Filter: `-- --filter-class Program104Sunny` or `-- --filter-tag Program104Sunny`.
// Related deeper coverage (edge/negative): passkey-registration-tests, invoke-metered-capability-tests
// (co-located), submit-tip-tests (co-located). This file is the named program-exit green bar only.
// 104-014 agent money path: path 2 is the automated register→402→pay→call sequence; leave 014
// free to add CLI/script documentation if still open concurrently.
#endregion

namespace Program104SunnyPaths_;

using CompleteAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.CompleteAgentKeyRegistration;
using CompleteAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.CompleteAgentTokenIssuance;
using StartAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.StartAgentKeyRegistration;
using StartAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.StartAgentTokenIssuance;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;

using Metered = TimeWarp.Architecture.Features.MeteredCapability.InvokeMeteredCapability;
using TipContract = TimeWarp.Architecture.Features.Tip.SubmitTip;

[TestTag("Program104Sunny")]
[TestTag("Integration")]
internal class SunnyPaths_
{
  private const string RpId = "localhost";
  private const string DeadPayTo = "0x000000000000000000000000000000000000dEaD";

  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
  private static MockFacilitatorClient FacilitatorMockFacilitatorClient = null!;
  private static TestApiService TestApiService => new(WebTestServerApplication.HttpClient, ContractSerializationDefaults.JsonSerializerOptions);

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SunnyPaths_>();

  public static async Task SetupOnce()
  {
    FacilitatorMockFacilitatorClient = new MockFacilitatorClient();
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync(
      configureWeb: serviceCollection => ConfigurePaidSurfaces(serviceCollection, FacilitatorMockFacilitatorClient));
#else
    HostGraph = await HostGraphFactory.CreateWebAsync(
      configureWeb: serviceCollection => ConfigurePaidSurfaces(serviceCollection, FacilitatorMockFacilitatorClient));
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

  public static async Task Human_Passkey_Onboard_Creates_Principal_And_Session()
  {
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator = new();
    CompletePasskeyRegistration.Command completeCommand = await BuildValidPasskeyRegistration(integrationSoftwareAuthenticator);

    HttpResponseMessage httpResponseMessage =
      await TestApiService.GetHttpResponseMessage(completeCommand, CancellationToken.None);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    setCookieValues.ShouldNotBeNull();
    setCookieValues.ShouldContain(
      value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));

    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    CompletePasskeyRegistration.Response? completeResponse =
      JsonSerializer.Deserialize<CompletePasskeyRegistration.Response>(
        json,
        ContractSerializationDefaults.JsonSerializerOptions);
    completeResponse.ShouldNotBeNull();
    completeResponse.PrincipalId.IsEmpty.ShouldBeFalse();

    GetCurrentSession.Response sessionResponse = await GetCurrentSessionWithCookie(setCookieValues);
    sessionResponse.IsAuthenticated.ShouldBeTrue();
    sessionResponse.PrincipalId.ShouldBe(completeResponse.PrincipalId);
  }

  public static async Task Agent_Register_Pay_Then_Call_Metered_Capability()
  {
    FacilitatorMockFacilitatorClient.Reset();
    FacilitatorMockFacilitatorClient.FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true };
    FacilitatorMockFacilitatorClient.FacilitatorSettleResult = new FacilitatorSettleResult
    {
      Success = true,
      Transaction = $"0xsunny-agent-{Guid.NewGuid():N}",
      Network = "eip155:84532",
      Payer = DeadPayTo,
    };

    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId principalId, string accessToken) =
      await RegisterAgentAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.DemoInvoke]);

    IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
    (await principalStore.GetPrincipalAsync(principalId))!.TrustTier.ShouldBe(TrustTier.Keyed);

    using HttpResponseMessage unpaidHttpResponseMessage = await GetMeteredWithBearer(accessToken, integrationSoftwareAgentKey);
    unpaidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
    unpaidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
    string challenge = unpaidHttpResponseMessage.Headers.GetValues(PaymentHeaders.PaymentRequired).Single();
    challenge.ShouldNotBeNullOrWhiteSpace();
    PaymentChallengeBuilder.TryDecodeHeaderPayload(challenge).ShouldNotBeNull();

    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });
    using HttpResponseMessage paidHttpResponseMessage = await GetMeteredWithBearer(accessToken, integrationSoftwareAgentKey, signature);

    paidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    paidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentResponse).ShouldBeTrue();
    string body = await paidHttpResponseMessage.Content.ReadAsStringAsync();
    Metered.Response? parsedResponse = JsonSerializer.Deserialize<Metered.Response>(
      body,
      ContractSerializationDefaults.JsonSerializerOptions);
    parsedResponse.ShouldNotBeNull();
    parsedResponse.FundingSource.ShouldBe(MeteredCapabilityGranted.FundingPayment);
    parsedResponse.Message.ShouldNotBeNullOrWhiteSpace();

    Principal? fundedPrincipal = await principalStore.GetPrincipalAsync(principalId);
    fundedPrincipal.ShouldNotBeNull();
    fundedPrincipal.TrustTier.ShouldBe(TrustTier.Funded);
    fundedPrincipal.IsFundedAndActive.ShouldBeTrue();
    FacilitatorMockFacilitatorClient.VerifyCalls.ShouldBe(1);
    FacilitatorMockFacilitatorClient.SettleCalls.ShouldBe(1);
  }

  public static async Task Voluntary_Tip_Settles_With_Mock_Facilitator()
  {
    FacilitatorMockFacilitatorClient.Reset();
    FacilitatorMockFacilitatorClient.FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true };
    FacilitatorMockFacilitatorClient.FacilitatorSettleResult = new FacilitatorSettleResult
    {
      Success = true,
      Transaction = $"0xsunny-tip-{Guid.NewGuid():N}",
      Network = "eip155:84532",
      Payer = DeadPayTo,
    };

    using HttpResponseMessage unpaidHttpResponseMessage = await GetTip();
    unpaidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
    unpaidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();

    string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });
    using HttpResponseMessage paidHttpResponseMessage = await GetTip(signature);

    paidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    paidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentResponse).ShouldBeTrue();
    string body = await paidHttpResponseMessage.Content.ReadAsStringAsync();
    TipContract.Response? parsedResponse =
      JsonSerializer.Deserialize<TipContract.Response>(body, ContractSerializationDefaults.JsonSerializerOptions);
    parsedResponse.ShouldNotBeNull();
    parsedResponse.Tip.ShouldBeTrue();
    parsedResponse.Message.ShouldContain("Thank you");
    FacilitatorMockFacilitatorClient.VerifyCalls.ShouldBe(1);
    FacilitatorMockFacilitatorClient.SettleCalls.ShouldBe(1);
  }

  private static void ConfigurePaidSurfaces(IServiceCollection serviceCollection, MockFacilitatorClient mockFacilitatorClient)
  {
    serviceCollection.RemoveAll<IFacilitatorClient>();
    serviceCollection.AddSingleton<IFacilitatorClient>(mockFacilitatorClient);

    serviceCollection.PostConfigure<MeteredCapabilityOptions>(meteredCapabilityOptions =>
    {
      meteredCapabilityOptions.Enabled = true;
      meteredCapabilityOptions.PayTo = DeadPayTo;
      meteredCapabilityOptions.Price = "$0.10";
      meteredCapabilityOptions.Resource = "/api/demo/metered-capability";
      meteredCapabilityOptions.Network = "eip155:84532";
      meteredCapabilityOptions.FacilitatorBase = FacilitatorUrls.X402Org;
    });

    serviceCollection.PostConfigure<TipOptions>(tipOptions =>
    {
      tipOptions.Enabled = true;
      tipOptions.PayTo = DeadPayTo;
      tipOptions.Price = "$0.10";
      tipOptions.Resource = "/api/tip";
      tipOptions.Network = "eip155:84532";
      tipOptions.FacilitatorBase = FacilitatorUrls.X402Org;
      tipOptions.RequiresFacilitatorAuth = false;
      tipOptions.HasFacilitatorAuth = false;
    });
  }

  private static async Task<CompletePasskeyRegistration.Command> BuildValidPasskeyRegistration(
    IntegrationSoftwareAuthenticator integrationSoftwareAuthenticator)
  {
    OneOf<StartPasskeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartPasskeyRegistration.Response>(
        new StartPasskeyRegistration.Command(),
        CancellationToken.None);
    start.IsT0.ShouldBeTrue("StartPasskeyRegistration should succeed for sunny-path setup.");

    byte[] challenge = ReadChallenge(start.AsT0.OptionsJson);
    string origin = WebTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);

    byte[] authenticatorData = integrationSoftwareAuthenticator.BuildAuthenticatorData(RpId, includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(authenticatorData);
    byte[] clientDataJson =
      IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, origin);

    return new CompletePasskeyRegistration.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AttestationObject = Base64Url.EncodeToString(attestationObject),
    };
  }

  private static async Task<(PrincipalId PrincipalId, string AccessToken)> RegisterAgentAndIssueToken(
    IntegrationSoftwareAgentKey integrationSoftwareAgentKey,
    List<string> scopes)
  {
    OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerStart =
      await WebTestServerApplication.GetResponse<StartAgentKeyRegistration.Response>(
        new StartAgentKeyRegistration.Command(),
        CancellationToken.None);
    registerStart.IsT0.ShouldBeTrue();
    byte[] registerChallenge = Base64Url.DecodeFromChars(registerStart.AsT0.Challenge);
    byte[] registerSignature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.Registration, registerChallenge);

    var registerCommand = new CompleteAgentKeyRegistration.Command
    {
      PublicKey = Base64Url.EncodeToString(integrationSoftwareAgentKey.SpkiPublicKey),
      Challenge = Base64Url.EncodeToString(registerChallenge),
      Signature = Base64Url.EncodeToString(registerSignature),
    };

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerResult =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(registerCommand, CancellationToken.None);
    registerResult.IsT0.ShouldBeTrue("Agent registration should succeed.");
    PrincipalId principalId = registerResult.AsT0.PrincipalId;
    await AgentScopeApprovals.ApproveAsync(WebTestServerApplication.WebApplicationHost.ServiceProvider, principalId, scopes);

    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenStart =
      await WebTestServerApplication.GetResponse<StartAgentTokenIssuance.Response>(
        new StartAgentTokenIssuance.Command(),
        CancellationToken.None);
    tokenStart.IsT0.ShouldBeTrue();
    byte[] tokenChallenge = Base64Url.DecodeFromChars(tokenStart.AsT0.Challenge);
    byte[] tokenSignature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, tokenChallenge);

    var tokenCommand = new CompleteAgentTokenIssuance.Command
    {
      KeyId = registerResult.AsT0.KeyId,
      Challenge = Base64Url.EncodeToString(tokenChallenge),
      Signature = Base64Url.EncodeToString(tokenSignature),
      Scopes = scopes,
    };

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
    tokenResult.IsT0.ShouldBeTrue("Token issuance should succeed.");

    return (principalId, tokenResult.AsT0.AccessToken);
  }

  private static async Task<HttpResponseMessage> GetMeteredWithBearer(
    string accessToken,
    IntegrationSoftwareAgentKey integrationSoftwareAgentKey,
    string? paymentSignature = null)
  {
    HttpClient httpClient = BoundAgentHttp.Create(
      WebTestServerApplication.HttpClient.BaseAddress,
      accessToken,
      integrationSoftwareAgentKey);
    if (!string.IsNullOrWhiteSpace(paymentSignature))
    {
      httpClient.DefaultRequestHeaders.TryAddWithoutValidation(
        PaymentHeaders.PaymentSignature,
        paymentSignature);
    }

    return await httpClient.GetAsync(Metered.Query.RouteTemplate);
  }

  private static async Task<HttpResponseMessage> GetTip(string? paymentSignature = null)
  {
    HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    if (!string.IsNullOrWhiteSpace(paymentSignature))
    {
      httpClient.DefaultRequestHeaders.TryAddWithoutValidation(
        PaymentHeaders.PaymentSignature,
        paymentSignature);
    }

    return await httpClient.GetAsync(TipContract.Query.RouteTemplate);
  }

  private static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(optionsJson);
    string challengeBase64Url = jsonDocument.RootElement.GetProperty("challenge").GetString()!;
    return Base64Url.DecodeFromChars(challengeBase64Url);
  }

  private static async Task<GetCurrentSession.Response> GetCurrentSessionWithCookie(
    IEnumerable<string> setCookieValues)
  {
    string? sessionCookie = setCookieValues.FirstOrDefault(
      value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    sessionCookie.ShouldNotBeNull("Expected a Set-Cookie header carrying the identity-session cookie.");

    using HttpClient isolatedHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    isolatedHttpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie.Split(';')[0]);

    HttpResponseMessage httpResponseMessage = await isolatedHttpClient.GetAsync(GetCurrentSession.Query.RouteTemplate);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();

    return JsonSerializer.Deserialize<GetCurrentSession.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetCurrentSession response deserialized to null.");
  }

  internal sealed class MockFacilitatorClient : IFacilitatorClient
  {
    public FacilitatorVerifyResult FacilitatorVerifyResult { get; set; } =
      new() { IsValid = false, InvalidReason = "invalid_payload" };

    public FacilitatorSettleResult FacilitatorSettleResult { get; set; } =
      new() { Success = false, ErrorReason = "not_implemented", Network = "eip155:84532" };

    public int VerifyCalls { get; private set; }
    public int SettleCalls { get; private set; }

    public void Reset()
    {
      VerifyCalls = 0;
      SettleCalls = 0;
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = false, InvalidReason = "invalid_payload" };
      FacilitatorSettleResult = new FacilitatorSettleResult
      {
        Success = false,
        ErrorReason = "not_implemented",
        Network = "eip155:84532",
      };
    }

    public Task<FacilitatorSupported> GetSupportedAsync(CancellationToken cancellationToken = default) =>
      Task.FromResult(new FacilitatorSupported
      {
        Kinds =
        [
          new FacilitatorKind { X402Version = 2, Scheme = "exact", Network = "eip155:84532" },
        ],
      });

    public Task<FacilitatorVerifyResult> VerifyAsync(
      FacilitatorPaymentRequest facilitatorPaymentRequest,
      CancellationToken cancellationToken = default)
    {
      VerifyCalls++;
      return Task.FromResult(FacilitatorVerifyResult);
    }

    public Task<FacilitatorSettleResult> SettleAsync(
      FacilitatorPaymentRequest facilitatorPaymentRequest,
      CancellationToken cancellationToken = default)
    {
      SettleCalls++;
      return Task.FromResult(FacilitatorSettleResult);
    }
  }
}
