#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:project $(SourceDirectory)libraries/timewarp-402/timewarp-402.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);api
#:include agentic-checkout-world-tests.cs

#region Purpose
// Real-host proof of the credit-pack bearer path: an agent buys the metered-API credit pack through
// the neutral api/checkout route, the UCP adapter, and the ACP adapter, and its ledger is credited once.
#endregion

#region Design
// Host: web-server through HostGraphFactory. configureWeb swaps IFacilitatorClient for
// CheckoutMockFacilitatorClient (agentic-checkout-world-tests.cs, no network) and PostConfigures
// CheckoutOptions on with a valid PayTo. Each case registers a fresh agent with a CheckoutAgentKey
// and issues an identity:read token (RegisterAgentAsync; identity:read needs no admin approval, and
// the checkout buyer context only needs the agent-token scheme to authenticate), so ledger balances
// never leak between cases. Agent tokens are DPoP-bound, so every bearer request also carries a
// fresh DPoP proof signed by that case's key (Agent, passed to SendAsync). The ledger is read through a fresh scope because the postgres ledger is
// scoped. Each request uses its own HttpClient (no cookie jar). The story per route: create a credit-pack session,
// complete unpaid (402 + PAYMENT-REQUIRED, zero facilitator calls, ledger unchanged), complete with a
// settled signature, then the ledger rise must equal the pack credit and the credits the session
// reports (CreditsGranted on the neutral view, order.credits_granted on UCP and ACP). A second
// complete is 409 and neither the balance nor the settle count moves. Deleting the
// SettlementFundingService call from CheckoutService.SettleAsync fails every bearer case (the
// balance stays at its starting value). Credit_Pack_Should_Refuse_A_Missing_Or_Forged_Bearer
// arms the mock to settle, so a charge before the buyer check would show as a facilitator call: a
// forged bearer on the neutral route and a missing bearer on UCP and ACP are each 401
// agent_bearer_required with no facilitator call. The neutral no-bearer case is in agentic-checkout-tests.cs.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgenticCheckout
{

  using System.Buffers.Text;
  using System.Net;
  using System.Net.Http.Headers;
  using System.Text;
  using System.Text.Json.Nodes;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.DependencyInjection.Extensions;
  using Microsoft.Extensions.Options;
  using Shouldly;
  using TimeWarp.Architecture.Features.AgenticCheckout.Application;
  using TimeWarp.Architecture.Features.Identity;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using TimeWarp.X402;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Integration")]
  internal class CreditPackCheckout_Given_
  {
    private const string PayTo = "0x000000000000000000000000000000000000dEaD";

    private static readonly decimal CreditPackCredit = DigitalOfferCatalog.Find(DigitalOfferCatalog.CreditPackOfferId)!.CreditAmount;

    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
    private static CheckoutMockFacilitatorClient CheckoutMockFacilitatorClient = null!;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<CreditPackCheckout_Given_>();

    public static async Task SetupOnce()
    {
      CheckoutMockFacilitatorClient = new CheckoutMockFacilitatorClient();
#if(api)
      HostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureWeb: serviceCollection => Configure(serviceCollection, CheckoutMockFacilitatorClient));
#else
      HostGraph = await HostGraphFactory.CreateWebAsync(configureWeb: serviceCollection => Configure(serviceCollection, CheckoutMockFacilitatorClient));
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

    public static async Task Neutral_Route_With_Agent_Bearer_Should_Credit_The_Ledger_Once()
    {
      Arm();
      (PrincipalId principalId, Agent agent) = await RegisterAgentAsync();
      decimal balanceBefore = await BalanceAsync(principalId);
      balanceBefore.ShouldBe(0m);

      JsonObject createdJsonObject = await ReadJsonAsync
      (
        await SendAsync(HttpMethod.Post, "/api/checkout/sessions", Items(DigitalOfferCatalog.CreditPackOfferId, 2), agent),
        HttpStatusCode.OK
      );
      string id = createdJsonObject["checkoutSessionView"]!["checkoutSessionId"]!.GetValue<string>();
      createdJsonObject["checkoutSessionView"]!["totalMinor"]!.GetValue<long>().ShouldBe(200);

      using HttpResponseMessage unpaidHttpResponseMessage = await SendAsync(HttpMethod.Post, "/api/checkout/sessions/" + id + "/complete", new JsonObject(), agent);
      unpaidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      string challengeJson = PaymentChallengeBuilder.TryDecodeHeaderPayload(unpaidHttpResponseMessage.Headers.GetValues(PaymentHeaders.PaymentRequired).Single())!;
      challengeJson.ShouldContain("/api/checkout/sessions/" + id + "/complete");
      challengeJson.ShouldContain("2.00");
      await ShouldBeUnchargedAsync(principalId, balanceBefore);

      CheckoutMockFacilitatorClient.Settle();
      using HttpResponseMessage paidHttpResponseMessage = await SendAsync
      (
        HttpMethod.Post,
        "/api/checkout/sessions/" + id + "/complete",
        new JsonObject { ["paymentToken"] = Signature() },
        agent
      );
      paidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentResponse).ShouldBeTrue();
      JsonObject completedViewJsonObject = (await ReadJsonAsync(paidHttpResponseMessage, HttpStatusCode.OK))["checkoutSessionView"]!.AsObject();
      completedViewJsonObject["checkoutSessionStatus"]!.GetValue<string>().ShouldBe("Completed");
      decimal creditsGranted = completedViewJsonObject["creditsGranted"]!.GetValue<decimal>();
      creditsGranted.ShouldBe(2 * CreditPackCredit);
      decimal balanceAfter = await ShouldBeCreditedAsync(principalId, balanceBefore, creditsGranted);

      JsonObject readJsonObject = await ReadJsonAsync(await SendAsync(HttpMethod.Get, "/api/checkout/sessions/" + id), HttpStatusCode.OK);
      readJsonObject["checkoutSessionView"]!["creditsGranted"]!.GetValue<decimal>().ShouldBe(creditsGranted);

      using HttpResponseMessage againHttpResponseMessage = await SendAsync
      (
        HttpMethod.Post,
        "/api/checkout/sessions/" + id + "/complete",
        new JsonObject { ["paymentToken"] = Signature() },
        agent
      );
      await ShouldNotCreditAgainAsync(againHttpResponseMessage, principalId, balanceAfter);
    }

    public static async Task Ucp_Adapter_With_Agent_Bearer_Should_Credit_The_Ledger_Once()
    {
      Arm();
      (PrincipalId principalId, Agent agent) = await RegisterAgentAsync();
      decimal balanceBefore = await BalanceAsync(principalId);

      string id = (await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/ucp/v1/checkout-sessions", UcpLineItems(DigitalOfferCatalog.CreditPackOfferId, 1), agent), HttpStatusCode.Created))
        ["id"]!.GetValue<string>();

      using HttpResponseMessage unpaidHttpResponseMessage = await SendAsync(HttpMethod.Post, "/ucp/v1/checkout-sessions/" + id + "/complete", new JsonObject(), agent);
      unpaidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
      (await ReadJsonAsync(unpaidHttpResponseMessage, HttpStatusCode.PaymentRequired))["messages"]![0]!["code"]!.GetValue<string>().ShouldBe("payment_required");
      await ShouldBeUnchargedAsync(principalId, balanceBefore);

      CheckoutMockFacilitatorClient.Settle();
      JsonObject completedJsonObject = await ReadJsonAsync
      (
        await SendAsync(HttpMethod.Post, "/ucp/v1/checkout-sessions/" + id + "/complete", UcpPayment(), agent),
        HttpStatusCode.OK
      );
      completedJsonObject["status"]!.GetValue<string>().ShouldBe("completed");
      decimal creditsGranted = completedJsonObject["order"]!["credits_granted"]!.GetValue<decimal>();
      creditsGranted.ShouldBe(CreditPackCredit);
      decimal balanceAfter = await ShouldBeCreditedAsync(principalId, balanceBefore, creditsGranted);

      using HttpResponseMessage againHttpResponseMessage = await SendAsync(HttpMethod.Post, "/ucp/v1/checkout-sessions/" + id + "/complete", UcpPayment(), agent);
      await ShouldNotCreditAgainAsync(againHttpResponseMessage, principalId, balanceAfter);
    }

    public static async Task Acp_Adapter_With_Agent_Bearer_Should_Credit_The_Ledger_Once()
    {
      Arm();
      (PrincipalId principalId, Agent agent) = await RegisterAgentAsync();
      decimal balanceBefore = await BalanceAsync(principalId);

      string id = (await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions", AcpItems(DigitalOfferCatalog.CreditPackOfferId, 1), agent), HttpStatusCode.Created))
        ["id"]!.GetValue<string>();

      using HttpResponseMessage unpaidHttpResponseMessage = await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions/" + id + "/complete", new JsonObject(), agent);
      unpaidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      unpaidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
      await ShouldBeUnchargedAsync(principalId, balanceBefore);

      CheckoutMockFacilitatorClient.Settle();
      JsonObject completedJsonObject = await ReadJsonAsync
      (
        await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions/" + id + "/complete", AcpPayment(), agent),
        HttpStatusCode.OK
      );
      completedJsonObject["status"]!.GetValue<string>().ShouldBe("completed");
      decimal creditsGranted = completedJsonObject["order"]!["credits_granted"]!.GetValue<decimal>();
      creditsGranted.ShouldBe(CreditPackCredit);
      decimal balanceAfter = await ShouldBeCreditedAsync(principalId, balanceBefore, creditsGranted);

      using HttpResponseMessage againHttpResponseMessage = await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions/" + id + "/complete", AcpPayment(), agent);
      await ShouldNotCreditAgainAsync(againHttpResponseMessage, principalId, balanceAfter);
    }

    public static async Task Credit_Pack_Should_Refuse_A_Missing_Or_Forged_Bearer()
    {
      Arm();
      CheckoutMockFacilitatorClient.Settle();

      string neutralId = (await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/api/checkout/sessions", Items(DigitalOfferCatalog.CreditPackOfferId, 1)), HttpStatusCode.OK))
        ["checkoutSessionView"]!["checkoutSessionId"]!.GetValue<string>();
      using HttpResponseMessage forgedHttpResponseMessage = await SendAsync
      (
        HttpMethod.Post,
        "/api/checkout/sessions/" + neutralId + "/complete",
        new JsonObject { ["paymentToken"] = Signature() },
        "not-a-real-agent-token"
      );
      forgedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
      (await forgedHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain(CheckoutService.ErrorAgentBearerRequired);

      string ucpId = (await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/ucp/v1/checkout-sessions", UcpLineItems(DigitalOfferCatalog.CreditPackOfferId, 1)), HttpStatusCode.Created))
        ["id"]!.GetValue<string>();
      using HttpResponseMessage ucpHttpResponseMessage = await SendAsync(HttpMethod.Post, "/ucp/v1/checkout-sessions/" + ucpId + "/complete", UcpPayment());
      (await ReadJsonAsync(ucpHttpResponseMessage, HttpStatusCode.Unauthorized))["messages"]![0]!["code"]!.GetValue<string>()
        .ShouldBe(CheckoutService.ErrorAgentBearerRequired);

      string acpId = (await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions", AcpItems(DigitalOfferCatalog.CreditPackOfferId, 1)), HttpStatusCode.Created))
        ["id"]!.GetValue<string>();
      using HttpResponseMessage acpHttpResponseMessage = await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions/" + acpId + "/complete", AcpPayment());
      acpHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
      (await acpHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain(CheckoutService.ErrorAgentBearerRequired);

      CheckoutMockFacilitatorClient.VerifyCalls.ShouldBe(0);
      CheckoutMockFacilitatorClient.SettleCalls.ShouldBe(0);
    }

    private static void Arm()
    {
      CheckoutOptions checkoutOptions = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IOptions<CheckoutOptions>>().Value;
      checkoutOptions.Enabled = true;
      checkoutOptions.PayTo = PayTo;
      CheckoutMockFacilitatorClient.Reset();
    }

    private static async Task ShouldBeUnchargedAsync(PrincipalId principalId, decimal balanceBefore)
    {
      CheckoutMockFacilitatorClient.VerifyCalls.ShouldBe(0);
      CheckoutMockFacilitatorClient.SettleCalls.ShouldBe(0);
      (await BalanceAsync(principalId)).ShouldBe(balanceBefore);
    }

    private static async Task<decimal> ShouldBeCreditedAsync(PrincipalId principalId, decimal balanceBefore, decimal creditsGranted)
    {
      CheckoutMockFacilitatorClient.SettleCalls.ShouldBe(1);
      decimal balanceAfter = await BalanceAsync(principalId);
      (balanceAfter - balanceBefore).ShouldBe(creditsGranted, "ledger rise must equal the session's credits granted");
      return balanceAfter;
    }

    private static async Task ShouldNotCreditAgainAsync(HttpResponseMessage againHttpResponseMessage, PrincipalId principalId, decimal balanceAfter)
    {
      againHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict, await againHttpResponseMessage.Content.ReadAsStringAsync());
      CheckoutMockFacilitatorClient.SettleCalls.ShouldBe(1);
      (await BalanceAsync(principalId)).ShouldBe(balanceAfter);
    }

    private static async Task<decimal> BalanceAsync(PrincipalId principalId)
    {
      using IServiceScope serviceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateScope();
      return await serviceScope.ServiceProvider.GetRequiredService<ICreditLedger>().GetBalanceAsync(principalId);
    }

    private sealed record Agent(string AccessToken, CheckoutAgentKey CheckoutAgentKey);

    private static async Task<(PrincipalId PrincipalId, Agent Agent)> RegisterAgentAsync()
    {
      CheckoutAgentKey checkoutAgentKey = new();
      OneOf.OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerStart =
        await WebTestServerApplication.GetResponse<StartAgentKeyRegistration.Response>(new StartAgentKeyRegistration.Command(), CancellationToken.None);
      byte[] registerChallenge = Base64Url.DecodeFromChars(registerStart.AsT0.Challenge);
      CompleteAgentKeyRegistration.Command registerCommand = new()
      {
        PublicKey = Base64Url.EncodeToString(checkoutAgentKey.SpkiPublicKey),
        Challenge = Base64Url.EncodeToString(registerChallenge),
        Signature = Base64Url.EncodeToString(checkoutAgentKey.Sign(AgentKeyCeremonyType.Registration, registerChallenge)),
      };
      OneOf.OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerResult =
        await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(registerCommand, CancellationToken.None);
      registerResult.IsT0.ShouldBeTrue("Agent key registration should succeed.");

      OneOf.OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenStart =
        await WebTestServerApplication.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);
      byte[] tokenChallenge = Base64Url.DecodeFromChars(tokenStart.AsT0.Challenge);
      CompleteAgentTokenIssuance.Command tokenCommand = new()
      {
        KeyId = registerResult.AsT0.KeyId,
        Challenge = Base64Url.EncodeToString(tokenChallenge),
        Signature = Base64Url.EncodeToString(checkoutAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, tokenChallenge)),
        Scopes = [AgentScopes.IdentityRead],
      };
      OneOf.OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult =
        await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
      tokenResult.IsT0.ShouldBeTrue("Agent token issuance should succeed.");

      return (registerResult.AsT0.PrincipalId, new Agent(tokenResult.AsT0.AccessToken, checkoutAgentKey));
    }

    private static JsonObject Items(string offerId, int quantity) =>
      new() { ["items"] = new JsonArray(new JsonObject { ["offerId"] = offerId, ["quantity"] = quantity }) };

    private static JsonObject UcpLineItems(string offerId, int quantity) =>
      new() { ["line_items"] = new JsonArray(new JsonObject { ["item"] = new JsonObject { ["id"] = offerId }, ["quantity"] = quantity }) };

    private static JsonObject AcpItems(string offerId, int quantity) =>
      new() { ["items"] = new JsonArray(new JsonObject { ["id"] = offerId, ["quantity"] = quantity }) };

    private static JsonObject UcpPayment() =>
      new() { ["payment_data"] = new JsonObject { ["handler_id"] = "x402", ["credential"] = new JsonObject { ["type"] = "x402", ["token"] = Signature() } } };

    private static JsonObject AcpPayment() =>
      new() { ["payment_data"] = new JsonObject { ["token"] = Signature(), ["provider"] = "x402" } };

    private static string Signature() =>
      PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });

    private static async Task<HttpResponseMessage> SendAsync(HttpMethod httpMethod, string path, JsonObject? bodyJsonObject = null, Agent? agent = null) =>
      await SendAsync(httpMethod, path, bodyJsonObject, agent?.AccessToken, agent?.CheckoutAgentKey);

    private static async Task<HttpResponseMessage> SendAsync(HttpMethod httpMethod, string path, JsonObject? bodyJsonObject, string? accessToken, CheckoutAgentKey? checkoutAgentKey = null)
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using HttpRequestMessage httpRequestMessage = new(httpMethod, path);
      if (bodyJsonObject is not null)
      {
        httpRequestMessage.Content = new StringContent(bodyJsonObject.ToJsonString(), Encoding.UTF8, "application/json");
      }

      if (accessToken is not null)
      {
        httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (checkoutAgentKey is not null)
        {
          httpRequestMessage.Headers.TryAddWithoutValidation
          (
            DPoPProof.HeaderName,
            checkoutAgentKey.CreateDPoPProof(httpMethod.Method, new Uri(httpClient.BaseAddress!, path), accessToken)
          );
        }
      }

      HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
      await httpResponseMessage.Content.LoadIntoBufferAsync();
      return httpResponseMessage;
    }

    private static async Task<JsonObject> ReadJsonAsync(HttpResponseMessage httpResponseMessage, HttpStatusCode expectedHttpStatusCode)
    {
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      httpResponseMessage.StatusCode.ShouldBe(expectedHttpStatusCode, body);
      return JsonNode.Parse(body)!.AsObject();
    }

    private static void Configure(IServiceCollection serviceCollection, CheckoutMockFacilitatorClient checkoutMockFacilitatorClient)
    {
      serviceCollection.RemoveAll<IFacilitatorClient>();
      serviceCollection.AddSingleton<IFacilitatorClient>(checkoutMockFacilitatorClient);
      serviceCollection.PostConfigure<CheckoutOptions>(static checkoutOptions =>
      {
        checkoutOptions.Enabled = true;
        checkoutOptions.PayTo = PayTo;
        checkoutOptions.Network = "eip155:84532";
        checkoutOptions.FacilitatorBase = FacilitatorUrls.X402Org;
        checkoutOptions.RequiresFacilitatorAuth = false;
        checkoutOptions.HasFacilitatorAuth = false;
      });
    }
  }

}
