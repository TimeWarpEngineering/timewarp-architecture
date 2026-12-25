#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:project $(SourceDirectory)libraries/timewarp-402/timewarp-402.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211
#:property DefineConstants=$(DefineConstants);api

#region Purpose
// Real-host proof: unpaid → 402 + PAYMENT-REQUIRED; prepaid credit → 200 + debit; mock settle → 200;
// continuous money-path E2E: register → token → 402 → pay → Funded → prepaid quota call.
#endregion

#region Design
// Host: web-server (agent bearer already wired). configureWeb replaces IFacilitatorClient with an
// in-test mock so settle never hits the network, and PostConfigures MeteredCapabilityOptions to
// Enabled+valid PayTo. (WebApplicationHost layers AppContext.BaseDirectory/appsettings.json after
// ContentRoot appsettings.Development.json, which re-applies the base Enabled:false — hermetic
// test hosts must force the paid surface on.) Free routes are not exercised here — only the
// metered path. C-create HostGraphFactory per class; isolated HttpClient per call.
// 104-014 Money_Path_E2E is one continuous method (not split cases) so CI owns the no-human agent
// register→pay→call story; unit-style 402/prepaid/settle cases above remain for regression pin.
// Money_Path_E2E_Register_Then_402_Then_Pay_Then_Prepaid_Quota: 5. "Quota" is server-side ledger
// balance (not a JWT claim). Seed residual credit, then call again with the SAME bearer and NO
// payment header — prepaid debit, no facilitator.
// Money_Path_E2E_Register_Then_402_Then_Pay_Then_Prepaid_Quota: Debit never demotes Funded.
// IntegrationSoftwareAgentKey: Deterministic software agent key for HTTP integration tests (local
// duplicate of suite fixture).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.MeteredCapability
{

  using System.Net;
  using System.Net.Http.Headers;
  using System.Buffers.Text;
  using System.Text.Json;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.DependencyInjection.Extensions;
  using Shouldly;
  using TimeWarp.Architecture.Features.Identity;
  using TimeWarp.Architecture.Features.MeteredCapability.Application;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using TimeWarp.X402;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.MeteredCapability.InvokeMeteredCapability;

  [TestTag("Integration")]
  internal class InvokeMeteredCapabilityEndpoint_Given_
  {
    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
    private static MockFacilitatorClient MockFacilitatorClient = null!;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<InvokeMeteredCapabilityEndpoint_Given_>();

    public static async Task SetupOnce()
    {
      MockFacilitatorClient = new MockFacilitatorClient();
#if(api)
      HostGraph = await HostGraphFactory.CreateWebWithApiAsync(
        configureWeb: serviceCollection => ReplaceFacilitator(serviceCollection, MockFacilitatorClient));
#else
      HostGraph = await HostGraphFactory.CreateWebAsync(
        configureWeb: serviceCollection => ReplaceFacilitator(serviceCollection, MockFacilitatorClient));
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

    private static readonly EvmTestSettlement EvmTestSettlement = new();

    public static async Task Payment_requires_the_signing_payer()
    {
      var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
      (_, string accessToken) = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.DemoInvoke]);
      Task<HttpResponseMessage> Invoke(string? credential) =>
        GetMeteredWithBearer(accessToken, integrationSoftwareAgentKey, credential: credential);

      using HttpResponseMessage unpaidHttpResponseMessage = await Invoke(null);
      MppChallenge mppChallenge = EvmTestWallet.Challenge(unpaidHttpResponseMessage);
      await EvmTestSettlement.CheckRefusalsAsync(Invoke, mppChallenge);
      string signed = EvmTestWallet.Credential(mppChallenge);
      using HttpResponseMessage paidHttpResponseMessage = await Invoke(signed);
      paidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      paidHttpResponseMessage.Headers.Contains(MppHeaders.PaymentReceipt).ShouldBeTrue();
      using HttpResponseMessage replayHttpResponseMessage = await Invoke(signed);
      replayHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      replayHttpResponseMessage.Headers.Contains(MppHeaders.PaymentReceipt).ShouldBeFalse();
    }

    public static async Task PaymentRequired_402_Given_No_Credit_And_No_Signature()
    {
      MockFacilitatorClient.Reset();
      var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
      (_, string accessToken) = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.DemoInvoke]);

      using HttpResponseMessage httpResponseMessage = await GetMeteredWithBearer(accessToken, integrationSoftwareAgentKey);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
      string challenge = httpResponseMessage.Headers.GetValues(PaymentHeaders.PaymentRequired).Single();
      challenge.ShouldNotBeNullOrWhiteSpace();
      string? json = PaymentChallengeBuilder.TryDecodeHeaderPayload(challenge);
      json.ShouldNotBeNull();
      json.ShouldContain("metered-capability");
    }

    public static async Task Ok_Given_Prepaid_Credit_Debits_Ledger()
    {
      MockFacilitatorClient.Reset();
      var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
      (PrincipalId principalId, string accessToken) = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.DemoInvoke]);

      ICreditLedger creditLedger = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<ICreditLedger>();
      await creditLedger.CreditAsync(principalId, 1.00m, $"seed-{principalId.Value:N}");

      using HttpResponseMessage httpResponseMessage = await GetMeteredWithBearer(accessToken, integrationSoftwareAgentKey);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(body, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.FundingSource.ShouldBe(MeteredCapabilityGranted.FundingCredit);
      parsedResponse.BalanceAfter.ShouldBe(0.90m);
      (await creditLedger.GetBalanceAsync(principalId)).ShouldBe(0.90m);
      MockFacilitatorClient.VerifyCalls.ShouldBe(0);
      MockFacilitatorClient.SettleCalls.ShouldBe(0);
    }

    public static async Task Ok_Given_Valid_Payment_Signature_With_Mock_Facilitator()
    {
      MockFacilitatorClient.Reset();
      MockFacilitatorClient.FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true };
      MockFacilitatorClient.FacilitatorSettleResult = new FacilitatorSettleResult
      {
        Success = true,
        Transaction = $"0xint-{Guid.NewGuid():N}",
        Network = "eip155:84532",
        Payer = "0x000000000000000000000000000000000000dEaD",
      };

      var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
      (PrincipalId principalId, string accessToken) = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.DemoInvoke]);

      IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
      (await principalStore.GetPrincipalAsync(principalId))!.TrustTier.ShouldBe(TrustTier.Keyed);

      string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });
      using HttpResponseMessage httpResponseMessage = await GetMeteredWithBearer(accessToken, integrationSoftwareAgentKey, signature);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentResponse).ShouldBeTrue();
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(body, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.FundingSource.ShouldBe(MeteredCapabilityGranted.FundingPayment);
      parsedResponse.BalanceAfter.ShouldBe(0m);
      ICreditLedger creditLedger = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<ICreditLedger>();
      (await creditLedger.GetBalanceAsync(principalId)).ShouldBe(0m);
      Principal? fundedPrincipal = await principalStore.GetPrincipalAsync(principalId);
      fundedPrincipal.ShouldNotBeNull();
      fundedPrincipal.TrustTier.ShouldBe(TrustTier.Funded);
      fundedPrincipal.IsFundedAndActive.ShouldBeTrue();
      MockFacilitatorClient.VerifyCalls.ShouldBe(1);
      MockFacilitatorClient.SettleCalls.ShouldBe(1);
    }

    public static async Task Unauthorized_Given_No_Bearer()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(Query.RouteTemplate);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    public static async Task Forbidden_Given_IdentityRead_Scope_Only()
    {
      var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
      (_, string accessToken) = await RegisterAndIssueToken(integrationSoftwareAgentKey, [AgentScopes.IdentityRead]);

      HttpResponseMessage httpResponseMessage = await GetMeteredWithBearer(accessToken, integrationSoftwareAgentKey);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    public static async Task Money_Path_E2E_Register_Then_402_Then_Pay_Then_Prepaid_Quota()
    {
      MockFacilitatorClient.Reset();
      MockFacilitatorClient.FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true };
      MockFacilitatorClient.FacilitatorSettleResult = new FacilitatorSettleResult
      {
        Success = true,
        Transaction = $"0xe2e-{Guid.NewGuid():N}",
        Network = "eip155:84532",
        Payer = "0x000000000000000000000000000000000000dEaD",
      };

      var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
      (PrincipalId principalId, string accessToken) = await RegisterAndIssueToken(
        integrationSoftwareAgentKey,
        [AgentScopes.DemoInvoke, AgentScopes.IdentityRead]);

      IPrincipalStore principalStore = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IPrincipalStore>();
      ICreditLedger creditLedger = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<ICreditLedger>();
      Principal? beforePayPrincipal = await principalStore.GetPrincipalAsync(principalId);
      beforePayPrincipal.ShouldNotBeNull();
      beforePayPrincipal.TrustTier.ShouldBe(TrustTier.Keyed);
      (await creditLedger.GetBalanceAsync(principalId)).ShouldBe(0m);

      using HttpResponseMessage unpaidHttpResponseMessage = await GetMeteredWithBearer(accessToken, integrationSoftwareAgentKey);
      unpaidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      unpaidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
      string challenge = unpaidHttpResponseMessage.Headers.GetValues(PaymentHeaders.PaymentRequired).Single();
      PaymentChallengeBuilder.TryDecodeHeaderPayload(challenge).ShouldNotBeNull();
      MockFacilitatorClient.VerifyCalls.ShouldBe(0);
      MockFacilitatorClient.SettleCalls.ShouldBe(0);

      string signature = PaymentChallengeBuilder.EncodeHeaderPayload(
        new { x402Version = 2, scheme = "exact", e2e = "104-014" });
      using HttpResponseMessage paidHttpResponseMessage = await GetMeteredWithBearer(accessToken, integrationSoftwareAgentKey, signature);
      paidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      paidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentResponse).ShouldBeTrue();
      Response? paidBodyResponse = JsonSerializer.Deserialize<Response>(
        await paidHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions);
      paidBodyResponse.ShouldNotBeNull();
      paidBodyResponse.FundingSource.ShouldBe(MeteredCapabilityGranted.FundingPayment);
      paidBodyResponse.BalanceAfter.ShouldBe(0m);
      Principal? afterPayPrincipal = await principalStore.GetPrincipalAsync(principalId);
      afterPayPrincipal.ShouldNotBeNull();
      afterPayPrincipal.TrustTier.ShouldBe(TrustTier.Funded);
      afterPayPrincipal.IsFundedAndActive.ShouldBeTrue();
      (await creditLedger.GetBalanceAsync(principalId)).ShouldBe(0m);
      MockFacilitatorClient.VerifyCalls.ShouldBe(1);
      MockFacilitatorClient.SettleCalls.ShouldBe(1);

      await creditLedger.CreditAsync(principalId, 0.25m, $"e2e-quota-{principalId.Value:N}");
      MockFacilitatorClient.Reset();
      using HttpResponseMessage prepaidHttpResponseMessage = await GetMeteredWithBearer(accessToken, integrationSoftwareAgentKey);
      prepaidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      Response? prepaidBodyResponse = JsonSerializer.Deserialize<Response>(
        await prepaidHttpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions);
      prepaidBodyResponse.ShouldNotBeNull();
      prepaidBodyResponse.FundingSource.ShouldBe(MeteredCapabilityGranted.FundingCredit);
      prepaidBodyResponse.BalanceAfter.ShouldBe(0.15m);
      (await creditLedger.GetBalanceAsync(principalId)).ShouldBe(0.15m);
      MockFacilitatorClient.VerifyCalls.ShouldBe(0);
      MockFacilitatorClient.SettleCalls.ShouldBe(0);

      Principal? stillFundedPrincipal = await principalStore.GetPrincipalAsync(principalId);
      stillFundedPrincipal.ShouldNotBeNull();
      stillFundedPrincipal.TrustTier.ShouldBe(TrustTier.Funded);
    }

    private static void ReplaceFacilitator(IServiceCollection serviceCollection, MockFacilitatorClient mockFacilitatorClient)
    {
      EvmTestSettlement.Register(serviceCollection);
      serviceCollection.RemoveAll<IFacilitatorClient>();
      serviceCollection.AddSingleton<IFacilitatorClient>(mockFacilitatorClient);
      serviceCollection.PostConfigure<MeteredCapabilityOptions>(meteredCapabilityOptions =>
      {
        meteredCapabilityOptions.Enabled = true;
        meteredCapabilityOptions.PayTo = "0x000000000000000000000000000000000000dEaD";
        meteredCapabilityOptions.Price = "$0.10";
        meteredCapabilityOptions.Resource = "/api/demo/metered-capability";
        meteredCapabilityOptions.MppSettings.RpcUri = new Uri("https://rpc.example.test");
        meteredCapabilityOptions.Network = "eip155:84532";
        meteredCapabilityOptions.FacilitatorBase = FacilitatorUrls.X402Org;
      });
    }

    private static async Task<(PrincipalId PrincipalId, string AccessToken)> RegisterAndIssueToken(
      IntegrationSoftwareAgentKey integrationSoftwareAgentKey,
      List<string> scopes)
    {
      OneOf.OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerStart =
        await WebTestServerApplication.GetResponse<StartAgentKeyRegistration.Response>(
          new StartAgentKeyRegistration.Command(),
          CancellationToken.None);
      byte[] registerChallenge = Base64Url.DecodeFromChars(registerStart.AsT0.Challenge);
      byte[] registerSignature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.Registration, registerChallenge);

      var registerCommand = new CompleteAgentKeyRegistration.Command
      {
        PublicKey = Base64Url.EncodeToString(integrationSoftwareAgentKey.SpkiPublicKey),
        Challenge = Base64Url.EncodeToString(registerChallenge),
        Signature = Base64Url.EncodeToString(registerSignature),
      };

      OneOf.OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerResult =
        await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(registerCommand, CancellationToken.None);
      registerResult.IsT0.ShouldBeTrue("Registration setup should succeed.");
      PrincipalId principalId = registerResult.AsT0.PrincipalId;
      await AgentScopeApprovals.ApproveAsync(WebTestServerApplication.WebApplicationHost.ServiceProvider, principalId, scopes);

      OneOf.OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenStart =
        await WebTestServerApplication.GetResponse<StartAgentTokenIssuance.Response>(
          new StartAgentTokenIssuance.Command(),
          CancellationToken.None);
      byte[] tokenChallenge = Base64Url.DecodeFromChars(tokenStart.AsT0.Challenge);
      byte[] tokenSignature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, tokenChallenge);

      var tokenCommand = new CompleteAgentTokenIssuance.Command
      {
        KeyId = registerResult.AsT0.KeyId,
        Challenge = Base64Url.EncodeToString(tokenChallenge),
        Signature = Base64Url.EncodeToString(tokenSignature),
        Scopes = scopes,
      };

      OneOf.OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult =
        await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
      tokenResult.IsT0.ShouldBeTrue("Token issuance setup should succeed.");

      return (principalId, tokenResult.AsT0.AccessToken);
    }

    private static async Task<HttpResponseMessage> GetMeteredWithBearer(
      string accessToken,
      IntegrationSoftwareAgentKey integrationSoftwareAgentKey,
      string? paymentSignature = null, string? credential = null)
    {
      using var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, Query.RouteTemplate);
      httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
      Uri requestUri = new(WebTestServerApplication.HttpClient.BaseAddress!, Query.RouteTemplate);
      using var agentKeyPair = integrationSoftwareAgentKey.ToAgentKeyPair();
      httpRequestMessage.Headers.TryAddWithoutValidation(
        DPoPProof.HeaderName,
        DPoPProof.Create(agentKeyPair, HttpMethod.Get.Method, DPoPProof.Htu(requestUri), accessToken));
      if (credential is not null)
      {
        httpRequestMessage.Headers.TryAddWithoutValidation(MppHeaders.PaymentAuthorization, credential);
      }

      if (!string.IsNullOrWhiteSpace(paymentSignature))
      {
        httpRequestMessage.Headers.TryAddWithoutValidation(
          PaymentHeaders.PaymentSignature,
          paymentSignature);
      }

      return await WebTestServerApplication.HttpClient.SendAsync(httpRequestMessage);
    }
  }

  internal sealed class IntegrationSoftwareAgentKey
  {
    private readonly byte[] D;
    private readonly byte[] X;
    private readonly byte[] Y;

    public IntegrationSoftwareAgentKey()
    {
      using var ecdsa =
        System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
      System.Security.Cryptography.ECParameters ecParameters = ecdsa.ExportParameters(includePrivateParameters: true);
      D = ecParameters.D!;
      X = ecParameters.Q.X!;
      Y = ecParameters.Q.Y!;
    }

    public byte[] SpkiPublicKey
    {
      get
      {
        using System.Security.Cryptography.ECDsa ecdsa = CreateEcdsa();
        return ecdsa.ExportSubjectPublicKeyInfo();
      }
    }

    public byte[] Sign(AgentKeyCeremonyType agentKeyCeremonyType, byte[] challenge)
    {
      byte[] signedData = AgentKeyProof.BuildSignedData(agentKeyCeremonyType, challenge);
      using System.Security.Cryptography.ECDsa ecdsa = CreateEcdsa();
      return ecdsa.SignData(
        signedData,
        System.Security.Cryptography.HashAlgorithmName.SHA256,
        System.Security.Cryptography.DSASignatureFormat.Rfc3279DerSequence);
    }

    internal AgentKeyPair ToAgentKeyPair()
    {
      using System.Security.Cryptography.ECDsa ecdsa = CreateEcdsa();
      return AgentKeyPair.FromPem(ecdsa.ExportPkcs8PrivateKeyPem());
    }

    private System.Security.Cryptography.ECDsa CreateEcdsa() =>
      System.Security.Cryptography.ECDsa.Create(
        new System.Security.Cryptography.ECParameters
        {
          Curve = System.Security.Cryptography.ECCurve.NamedCurves.nistP256,
          D = D,
          Q = new System.Security.Cryptography.ECPoint { X = X, Y = Y },
        });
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
