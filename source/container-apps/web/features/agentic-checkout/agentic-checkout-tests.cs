#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:project $(SourceDirectory)libraries/timewarp-402/timewarp-402.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211
#:property DefineConstants=$(DefineConstants);api

#region Purpose
// Real-host proof of agentic checkout: the neutral api/checkout operations and the UCP and ACP
// adapters each run create → readJsonObject → update → complete (402, then settled) and create → cancel.
#endregion

#region Design
// Host: web-server through HostGraphFactory, so routing, the generated FastEndpoints, and the
// mediator are the production ones. configureWeb swaps IFacilitatorClient for an in-test mock (no
// network) and PostConfigures CheckoutOptions on with a valid PayTo; ForcePayment flips Enabled on
// the live options for the 503 case. Each request uses its own HttpClient (no cookie jar).
// A settled payment is the mock's verify + settle result; the signature is any base64 x402 JSON.
// The credit-pack case proves no charge happens without an agent bearer (401, zero facilitator
// calls). Discovery documents are fetched while payment is on and must never be 402.
// CheckoutContracts_Given_ round-trips the sessionJsonObject snapshot and a create command through
// ContractSerializationDefaults (typed id, enum as a string, readJsonObject-only collections).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgenticCheckout
{

  using System.Net;
  using System.Text;
  using System.Text.Json;
  using System.Text.Json.Nodes;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.DependencyInjection.Extensions;
  using Microsoft.Extensions.Options;
  using Shouldly;
  using TimeWarp.Architecture.Features.AgenticCheckout.Application;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Jaribu;
  using TimeWarp.X402;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Integration")]
  internal class AgenticCheckout_Given_
  {
    private const string PayTo = "0x000000000000000000000000000000000000dEaD";

    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
    private static CheckoutMockFacilitatorClient CheckoutMockFacilitatorClient = null!;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AgenticCheckout_Given_>();

    public static async Task SetupOnce()
    {
      CheckoutMockFacilitatorClient = new CheckoutMockFacilitatorClient();
#if(api)
      HostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureWeb: services => Configure(services, CheckoutMockFacilitatorClient));
#else
      HostGraph = await HostGraphFactory.CreateWebAsync(configureWeb: services => Configure(services, CheckoutMockFacilitatorClient));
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

    public static async Task Offers_Should_List_The_Tip_And_The_Credit_Pack()
    {
      ForcePayment(true);
      JsonObject bodyJsonObject = await ReadJsonAsync(await SendAsync(HttpMethod.Get, "/api/checkout/offers"), HttpStatusCode.OK);

      bodyJsonObject["currency"]!.GetValue<string>().ShouldBe("USD");
      bodyJsonObject["paymentEnabled"]!.GetValue<bool>().ShouldBeTrue();
      string[] offerIds = [.. bodyJsonObject["offers"]!.AsArray().Select(static offer => offer!["offerId"]!.GetValue<string>())];
      offerIds.ShouldBe(["tip", "metered-api-credit-pack"]);
    }

    public static async Task Neutral_Create_Get_Update_Complete_Should_Charge_The_Session_Total()
    {
      ForcePayment(true);
      CheckoutMockFacilitatorClient.Reset();
      JsonObject createdJsonObject = await ReadJsonAsync
      (
        await SendAsync(HttpMethod.Post, "/api/checkout/sessions", Items("tip", 1)),
        HttpStatusCode.OK
      );
      JsonObject sessionJsonObject = createdJsonObject["checkoutSessionView"]!.AsObject();
      string id = sessionJsonObject["checkoutSessionId"]!.GetValue<string>();
      sessionJsonObject["checkoutSessionStatus"]!.GetValue<string>().ShouldBe("ReadyForPayment");
      sessionJsonObject["totalMinor"]!.GetValue<long>().ShouldBe(10);

      JsonObject readJsonObject = await ReadJsonAsync(await SendAsync(HttpMethod.Get, "/api/checkout/sessions/" + id), HttpStatusCode.OK);
      readJsonObject["checkoutSessionView"]!["checkoutSessionId"]!.GetValue<string>().ShouldBe(id);

      JsonObject updatedJsonObject = await ReadJsonAsync
      (
        await SendAsync(HttpMethod.Put, "/api/checkout/sessions/" + id, Items("tip", 3)),
        HttpStatusCode.OK
      );
      updatedJsonObject["checkoutSessionView"]!["totalMinor"]!.GetValue<long>().ShouldBe(30);

      using HttpResponseMessage unpaidHttpResponseMessage = await SendAsync(HttpMethod.Post, "/api/checkout/sessions/" + id + "/complete", new JsonObject());
      unpaidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      string challenge = unpaidHttpResponseMessage.Headers.GetValues(PaymentHeaders.PaymentRequired).Single();
      string challengeJson = PaymentChallengeBuilder.TryDecodeHeaderPayload(challenge)!;
      challengeJson.ShouldContain("/api/checkout/sessions/" + id + "/complete");
      challengeJson.ShouldContain("0.30");
      CheckoutMockFacilitatorClient.VerifyCalls.ShouldBe(0);

      CheckoutMockFacilitatorClient.Settle();
      using HttpResponseMessage paidHttpResponseMessage = await SendAsync
      (
        HttpMethod.Post,
        "/api/checkout/sessions/" + id + "/complete",
        new JsonObject { ["paymentToken"] = Signature() }
      );
      paidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentResponse).ShouldBeTrue();
      JsonObject completedJsonObject = await ReadJsonAsync(paidHttpResponseMessage, HttpStatusCode.OK);
      completedJsonObject["checkoutSessionView"]!["checkoutSessionStatus"]!.GetValue<string>().ShouldBe("Completed");
      completedJsonObject["checkoutSessionView"]!["paymentTransaction"]!.GetValue<string>().ShouldStartWith("0xcheckout-");
      CheckoutMockFacilitatorClient.SettleCalls.ShouldBe(1);

      using HttpResponseMessage againHttpResponseMessage = await SendAsync(HttpMethod.Post, "/api/checkout/sessions/" + id + "/complete", new JsonObject());
      againHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    public static async Task Neutral_Cancel_Should_Close_The_Session()
    {
      ForcePayment(true);
      string id = (await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/api/checkout/sessions", Items("tip", 1)), HttpStatusCode.OK))
        ["checkoutSessionView"]!["checkoutSessionId"]!.GetValue<string>();

      JsonObject canceledJsonObject = await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/api/checkout/sessions/" + id + "/cancel"), HttpStatusCode.OK);
      canceledJsonObject["checkoutSessionView"]!["checkoutSessionStatus"]!.GetValue<string>().ShouldBe("Canceled");
      (await SendAsync(HttpMethod.Post, "/api/checkout/sessions/" + id + "/cancel")).StatusCode.ShouldBe(HttpStatusCode.OK);
      (await SendAsync(HttpMethod.Post, "/api/checkout/sessions/" + id + "/complete", new JsonObject())).StatusCode.ShouldBe(HttpStatusCode.Conflict);
      (await SendAsync(HttpMethod.Put, "/api/checkout/sessions/" + id, Items("tip", 2))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    public static async Task Neutral_Should_Reject_Bad_Carts_And_Unknown_Sessions()
    {
      (await SendAsync(HttpMethod.Post, "/api/checkout/sessions", Items("no-such-offer", 1))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      (await SendAsync(HttpMethod.Post, "/api/checkout/sessions", Items("tip", 0))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      (await SendAsync(HttpMethod.Post, "/api/checkout/sessions", new JsonObject { ["items"] = new JsonArray() })).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      (await SendAsync(HttpMethod.Get, "/api/checkout/sessions/" + Guid.NewGuid())).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    public static async Task Complete_Should_Answer_503_Not_402_When_Payment_Is_Disabled()
    {
      ForcePayment(false);
      try
      {
        string id = (await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/api/checkout/sessions", Items("tip", 1)), HttpStatusCode.OK))
          ["checkoutSessionView"]!["checkoutSessionId"]!.GetValue<string>();

        using HttpResponseMessage httpResponseMessage = await SendAsync(HttpMethod.Post, "/api/checkout/sessions/" + id + "/complete", new JsonObject());
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeFalse();
        (await httpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("checkout_payment_disabled");

        using HttpResponseMessage ucpHttpResponseMessage = await SendAsync(HttpMethod.Post, "/ucp/v1/checkout-sessions/" + id + "/complete", new JsonObject());
        ucpHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
      }
      finally
      {
        ForcePayment(true);
      }
    }

    public static async Task Credit_Pack_Should_Need_An_Agent_Bearer_Before_Any_Charge()
    {
      ForcePayment(true);
      CheckoutMockFacilitatorClient.Reset();
      string id = (await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/api/checkout/sessions", Items("metered-api-credit-pack", 1)), HttpStatusCode.OK))
        ["checkoutSessionView"]!["checkoutSessionId"]!.GetValue<string>();

      using HttpResponseMessage httpResponseMessage = await SendAsync
      (
        HttpMethod.Post,
        "/api/checkout/sessions/" + id + "/complete",
        new JsonObject { ["paymentToken"] = Signature() }
      );

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
      (await httpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("agent_bearer_required");
      CheckoutMockFacilitatorClient.VerifyCalls.ShouldBe(0);
      CheckoutMockFacilitatorClient.SettleCalls.ShouldBe(0);
    }

    public static async Task Ucp_Adapter_Should_Run_Create_Get_Update_Complete_And_Cancel()
    {
      ForcePayment(true);
      CheckoutMockFacilitatorClient.Reset();
      JsonObject createdJsonObject = await ReadJsonAsync
      (
        await SendAsync(HttpMethod.Post, "/ucp/v1/checkout-sessions", UcpLineItems("tip", 1)),
        HttpStatusCode.Created
      );
      string id = createdJsonObject["id"]!.GetValue<string>();
      createdJsonObject["status"]!.GetValue<string>().ShouldBe("ready_for_complete");
      createdJsonObject["ucp"]!["version"]!.GetValue<string>().ShouldNotBeNullOrWhiteSpace();
      createdJsonObject["line_items"]![0]!["item"]!["id"]!.GetValue<string>().ShouldBe("tip");
      await ShouldCarrySchemaRequiredMembersAsync(createdJsonObject);

      JsonObject readJsonObject = await ReadJsonAsync(await SendAsync(HttpMethod.Get, "/ucp/v1/checkout-sessions/" + id), HttpStatusCode.OK);
      readJsonObject["id"]!.GetValue<string>().ShouldBe(id);

      JsonObject updatedJsonObject = await ReadJsonAsync(await SendAsync(HttpMethod.Put, "/ucp/v1/checkout-sessions/" + id, UcpLineItems("tip", 2)), HttpStatusCode.OK);
      Total(updatedJsonObject["totals"]!.AsArray()).ShouldBe(20);

      using HttpResponseMessage unpaidHttpResponseMessage = await SendAsync(HttpMethod.Post, "/ucp/v1/checkout-sessions/" + id + "/complete", new JsonObject());
      unpaidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      unpaidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
      JsonObject unpaidJsonObject = await ReadJsonAsync(unpaidHttpResponseMessage, HttpStatusCode.PaymentRequired);
      unpaidJsonObject["messages"]![0]!["code"]!.GetValue<string>().ShouldBe("payment_required");

      CheckoutMockFacilitatorClient.Settle();
      JsonObject completedJsonObject = await ReadJsonAsync
      (
        await SendAsync
        (
          HttpMethod.Post,
          "/ucp/v1/checkout-sessions/" + id + "/complete",
          new JsonObject { ["payment_data"] = new JsonObject { ["handler_id"] = "x402", ["credential"] = new JsonObject { ["type"] = "x402", ["token"] = Signature() } } }
        ),
        HttpStatusCode.OK
      );
      completedJsonObject["status"]!.GetValue<string>().ShouldBe("completed");
      completedJsonObject["order"]!["id"]!.GetValue<string>().ShouldBe(id);

      string canceledId = (await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/ucp/v1/checkout-sessions", UcpLineItems("tip", 1)), HttpStatusCode.Created))["id"]!.GetValue<string>();
      JsonObject canceledJsonObject = await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/ucp/v1/checkout-sessions/" + canceledId + "/cancel"), HttpStatusCode.OK);
      canceledJsonObject["status"]!.GetValue<string>().ShouldBe("canceled");
      (await SendAsync(HttpMethod.Get, "/ucp/v1/checkout-sessions/not-a-session")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    public static async Task Acp_Adapter_Should_Run_Create_Get_Update_Complete_And_Cancel()
    {
      ForcePayment(true);
      CheckoutMockFacilitatorClient.Reset();
      using HttpResponseMessage createdHttpResponseMessage = await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions", AcpItems("tip", 1));
      createdHttpResponseMessage.Headers.GetValues("API-Version").Single().ShouldNotBeNullOrWhiteSpace();
      JsonObject createdJsonObject = await ReadJsonAsync(createdHttpResponseMessage, HttpStatusCode.Created);
      string id = createdJsonObject["id"]!.GetValue<string>();
      createdJsonObject["status"]!.GetValue<string>().ShouldBe("ready_for_payment");
      createdJsonObject["currency"]!.GetValue<string>().ShouldBe("usd");
      foreach (string member in (string[])["capabilities", "line_items", "fulfillment_options", "totals", "messages", "links"])
      {
        createdJsonObject.ContainsKey(member).ShouldBeTrue(member);
      }

      JsonObject readJsonObject = await ReadJsonAsync(await SendAsync(HttpMethod.Get, "/acp/v1/checkout_sessions/" + id), HttpStatusCode.OK);
      readJsonObject["id"]!.GetValue<string>().ShouldBe(id);

      JsonObject updatedJsonObject = await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions/" + id, AcpItems("tip", 4)), HttpStatusCode.OK);
      Total(updatedJsonObject["totals"]!.AsArray()).ShouldBe(40);

      using HttpResponseMessage unpaidHttpResponseMessage = await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions/" + id + "/complete", new JsonObject());
      unpaidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      unpaidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();

      CheckoutMockFacilitatorClient.Settle();
      JsonObject completedJsonObject = await ReadJsonAsync
      (
        await SendAsync
        (
          HttpMethod.Post,
          "/acp/v1/checkout_sessions/" + id + "/complete",
          new JsonObject { ["payment_data"] = new JsonObject { ["token"] = Signature(), ["provider"] = "x402" } }
        ),
        HttpStatusCode.OK
      );
      completedJsonObject["status"]!.GetValue<string>().ShouldBe("completed");
      completedJsonObject["order"]!["checkout_session_id"]!.GetValue<string>().ShouldBe(id);
      (await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions/" + id + "/cancel")).StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);

      string canceledId = (await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions", AcpItems("tip", 1)), HttpStatusCode.Created))["id"]!.GetValue<string>();
      JsonObject canceledJsonObject = await ReadJsonAsync(await SendAsync(HttpMethod.Post, "/acp/v1/checkout_sessions/" + canceledId + "/cancel"), HttpStatusCode.OK);
      canceledJsonObject["status"]!.GetValue<string>().ShouldBe("canceled");
    }

    public static async Task Discovery_Documents_Should_Never_Answer_402_While_Payment_Is_On()
    {
      ForcePayment(true);
      foreach (string path in (string[])["/.well-known/ucp", "/.well-known/acp.json", "/ucp/v1/schemas/checkout-sessionJsonObject.json", "/api/checkout/offers"])
      {
        using HttpResponseMessage httpResponseMessage = await SendAsync(HttpMethod.Get, path);
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, path);
        httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeFalse(path);
      }
    }

    private static async Task ShouldCarrySchemaRequiredMembersAsync(JsonObject sessionJsonObject)
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      string schema = await httpClient.GetStringAsync("/ucp/v1/schemas/checkout-sessionJsonObject.json");
      using JsonDocument jsonDocument = JsonDocument.Parse(schema);
      foreach (JsonElement required in jsonDocument.RootElement.GetProperty("required").EnumerateArray())
      {
        sessionJsonObject.ContainsKey(required.GetString()!).ShouldBeTrue(required.GetString());
      }
    }

    private static long Total(JsonArray totalsJsonArray) =>
      totalsJsonArray.Single(static total => total!["type"]!.GetValue<string>() == "total")!["amount"]!.GetValue<long>();

    private static JsonObject Items(string offerId, int quantity) =>
      new() { ["items"] = new JsonArray(new JsonObject { ["offerId"] = offerId, ["quantity"] = quantity }) };

    private static JsonObject UcpLineItems(string offerId, int quantity) =>
      new() { ["line_items"] = new JsonArray(new JsonObject { ["item"] = new JsonObject { ["id"] = offerId }, ["quantity"] = quantity }) };

    private static JsonObject AcpItems(string offerId, int quantity) =>
      new() { ["items"] = new JsonArray(new JsonObject { ["id"] = offerId, ["quantity"] = quantity }) };

    private static string Signature() =>
      PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });

    private static async Task<HttpResponseMessage> SendAsync(HttpMethod httpMethod, string path, JsonObject? bodyJsonObject = null)
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using HttpRequestMessage httpRequestMessage = new(httpMethod, path);
      if (bodyJsonObject is not null)
      {
        httpRequestMessage.Content = new StringContent(bodyJsonObject.ToJsonString(), Encoding.UTF8, "application/json");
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
      serviceCollection.PostConfigure<CheckoutOptions>(static options =>
      {
        options.Enabled = true;
        options.PayTo = PayTo;
        options.Network = "eip155:84532";
        options.FacilitatorBase = FacilitatorUrls.X402Org;
        options.RequiresFacilitatorAuth = false;
        options.HasFacilitatorAuth = false;
      });
    }

    private static void ForcePayment(bool enabled)
    {
      CheckoutOptions checkoutOptions = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IOptions<CheckoutOptions>>().Value;
      checkoutOptions.Enabled = enabled;
      checkoutOptions.PayTo = PayTo;
    }
  }

  [TestTag("Unit")]
  internal class CheckoutContracts_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<CheckoutContracts_Given_>();

    public static Task Session_Response_Should_Round_Trip()
    {
      CheckoutSessionId checkoutSessionId = CheckoutSessionId.New();
      CreateCheckoutSession.Response response = new
      (
        new CheckoutSessionView
        (
          checkoutSessionId,
          CheckoutSessionStatus.Completed,
          "USD",
          [new CheckoutLineItemView("tip", "Voluntary tip", 2, 10, 20)],
          20,
          DateTimeOffset.Parse("2026-12-11T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture),
          "0xabc",
          0m
        )
      );

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      json.ShouldContain("\"checkoutSessionStatus\":\"Completed\"");
      json.ShouldContain(checkoutSessionId.ToString());
      CreateCheckoutSession.Response? roundTrippedResponse = JsonSerializer.Deserialize<CreateCheckoutSession.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);

      roundTrippedResponse.ShouldNotBeNull();
      roundTrippedResponse.CheckoutSessionView.CheckoutSessionId.ShouldBe(checkoutSessionId);
      roundTrippedResponse.CheckoutSessionView.CheckoutSessionStatus.ShouldBe(CheckoutSessionStatus.Completed);
      roundTrippedResponse.CheckoutSessionView.LineItems.Single().AmountMinor.ShouldBe(20);
      roundTrippedResponse.CheckoutSessionView.PaymentTransaction.ShouldBe("0xabc");
      return Task.CompletedTask;
    }

    public static Task Create_Command_Should_Round_Trip()
    {
      CreateCheckoutSession.Command command = new() { Items = [new CheckoutItem { OfferId = "tip", Quantity = 3 }] };

      string json = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      CreateCheckoutSession.Command? roundTrippedCommand = JsonSerializer.Deserialize<CreateCheckoutSession.Command>(json, ContractSerializationDefaults.JsonSerializerOptions);

      roundTrippedCommand.ShouldNotBeNull();
      roundTrippedCommand.Items.Single().OfferId.ShouldBe("tip");
      roundTrippedCommand.Items.Single().Quantity.ShouldBe(3);
      return Task.CompletedTask;
    }

    public static Task Items_Validator_Should_Bound_The_Cart()
    {
      CheckoutItemsValidator checkoutItemsValidator = new();
      CreateCheckoutSession.Command emptyCommand = new() { Items = [] };
      CreateCheckoutSession.Command tooManyCommand = new() { Items = [.. Enumerable.Range(0, 11).Select(static _ => new CheckoutItem { OfferId = "tip", Quantity = 1 })] };
      CreateCheckoutSession.Command badQuantityCommand = new() { Items = [new CheckoutItem { OfferId = "tip", Quantity = 101 }] };
      CreateCheckoutSession.Command goodCommand = new() { Items = [new CheckoutItem { OfferId = "tip", Quantity = 100 }] };

      checkoutItemsValidator.Validate(emptyCommand).IsValid.ShouldBeFalse();
      checkoutItemsValidator.Validate(tooManyCommand).IsValid.ShouldBeFalse();
      checkoutItemsValidator.Validate(badQuantityCommand).IsValid.ShouldBeFalse();
      checkoutItemsValidator.Validate(goodCommand).IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }
  }

  internal sealed class CheckoutMockFacilitatorClient : IFacilitatorClient
  {
    public FacilitatorVerifyResult FacilitatorVerifyResult { get; set; } = new() { IsValid = false, InvalidReason = "invalid_payload" };

    public FacilitatorSettleResult FacilitatorSettleResult { get; set; } = new() { Success = false, ErrorReason = "not_implemented", Network = "eip155:84532" };

    public int VerifyCalls { get; private set; }

    public int SettleCalls { get; private set; }

    public void Reset()
    {
      VerifyCalls = 0;
      SettleCalls = 0;
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = false, InvalidReason = "invalid_payload" };
      FacilitatorSettleResult = new FacilitatorSettleResult { Success = false, ErrorReason = "not_implemented", Network = "eip155:84532" };
    }

    public void Settle()
    {
      FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true };
      FacilitatorSettleResult = new FacilitatorSettleResult
      {
        Success = true,
        Transaction = $"0xcheckout-{Guid.NewGuid():N}",
        Network = "eip155:84532",
        Payer = "0x000000000000000000000000000000000000dEaD",
      };
    }

    public Task<FacilitatorSupported> GetSupportedAsync(CancellationToken cancellationToken = default) =>
      Task.FromResult(new FacilitatorSupported { Kinds = [new FacilitatorKind { X402Version = 2, Scheme = "exact", Network = "eip155:84532" }] });

    public Task<FacilitatorVerifyResult> VerifyAsync(FacilitatorPaymentRequest facilitatorPaymentRequest, CancellationToken cancellationToken = default)
    {
      VerifyCalls++;
      return Task.FromResult(FacilitatorVerifyResult);
    }

    public Task<FacilitatorSettleResult> SettleAsync(FacilitatorPaymentRequest facilitatorPaymentRequest, CancellationToken cancellationToken = default)
    {
      SettleCalls++;
      return Task.FromResult(FacilitatorSettleResult);
    }
  }

}
