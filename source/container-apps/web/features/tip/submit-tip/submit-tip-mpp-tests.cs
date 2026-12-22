#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:project $(SourceDirectory)libraries/timewarp-402/timewarp-402.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);api

#region Purpose
// Real-host proof of MPP beside x402 on the tip jar: one 402 carries both challenges, an MPP hash credential pays once with a Payment-Receipt, and GET /openapi.json lists x-payment-info on paid operations only.
#endregion

#region Design
// Host: web-server with TipOptions enabled and MppSettings pointing at a fake RPC URL; the
// IEvmReceiptReader is replaced by StubEvmReceiptReader, so no chain is reached. The test reads
// the challenge from the raw WWW-Authenticate value, seeds a receipt whose Transfer log matches
// the decoded request, and echoes the challenge in an Authorization: Payment credential, which
// is what an MPP client does. A second use of the same tx hash is a 402 verification-failed. The
// x402 path is covered unchanged by submit-tip-tests.cs (same handler). Disabled stays 503 with
// no challenge of either kind.
// Discovery shape (task 612): each paid operation here has one MPP method (evm), so its
// x-payment-info is the single-offer shorthand: the offer's members directly, no offers array.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Tip
{

  using System.Net;
  using System.Numerics;
  using System.Text.Json;
  using System.Text.Json.Nodes;
  using System.Text.RegularExpressions;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.DependencyInjection.Extensions;
  using Shouldly;
  using TimeWarp.Architecture.Features.Tip.Application;
  using TimeWarp.Architecture.Payment;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Jaribu;
  using TimeWarp.X402;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Tip.SubmitTip;

  [TestTag("Integration")]
  internal partial class SubmitTipMpp_Given_
  {
    private const string PayTo = "0x000000000000000000000000000000000000dEaD";
    private const string Payer = "0x1111111111111111111111111111111111111111";

    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
    private static readonly StubEvmReceiptReader StubEvmReceiptReader = new();

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SubmitTipMpp_Given_>();

    public static async Task SetupOnce()
    {
#if(api)
      HostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureWeb: ConfigureMpp);
#else
      HostGraph = await HostGraphFactory.CreateWebAsync(configureWeb: ConfigureMpp);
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

    public static async Task PaymentRequired_402_Carries_X402_And_Mpp_Challenges()
    {
      using HttpResponseMessage httpResponseMessage = await GetTip();

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
      PaymentChallengeBuilder.TryDecodeHeaderPayload(httpResponseMessage.Headers.GetValues(PaymentHeaders.PaymentRequired).Single())!.ShouldContain("api/tip");
      string authenticate = PaymentAuthenticate(httpResponseMessage);
      authenticate.ShouldStartWith("Payment id=\"");
      authenticate.ShouldContain("method=\"evm\"");
      authenticate.ShouldContain("intent=\"charge\"");
      authenticate.ShouldNotContain("header=");
      httpResponseMessage.Headers.CacheControl!.NoStore.ShouldBeTrue();

      MppChallenge mppChallenge = ParseChallenge(authenticate);
      using JsonDocument requestJsonDocument = MppRail.TryDecodeJson(mppChallenge.Request)!;
      JsonElement requestJsonElement = requestJsonDocument.RootElement;
      requestJsonElement.GetProperty("amount").GetString().ShouldBe("100000");
      requestJsonElement.GetProperty("currency").GetString().ShouldBe(EvmNetworks.BaseSepoliaUsdc);
      requestJsonElement.GetProperty("recipient").GetString().ShouldBe(PayTo);
      requestJsonElement.GetProperty("externalId").GetString().ShouldBe("/api/tip");
      requestJsonElement.GetProperty("methodDetails").GetProperty("chainId").GetInt64().ShouldBe(84532);

      using var bodyJsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
      bodyJsonDocument.RootElement.GetProperty("type").GetString().ShouldBe(MppProblemTypes.PaymentRequired);
    }

    public static async Task Ok_With_Payment_Receipt_Given_Mpp_Credential_Then_Replay_Is_402()
    {
      using HttpResponseMessage challengeHttpResponseMessage = await GetTip();
      MppChallenge mppChallenge = ParseChallenge(PaymentAuthenticate(challengeHttpResponseMessage));
      string hash = "0x" + Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
      StubEvmReceiptReader.Add(Receipt(hash, "100000"));
      string credential = MppCredential.Encode(mppChallenge, new JsonObject { ["type"] = "hash", ["hash"] = hash });

      using HttpResponseMessage paidHttpResponseMessage = await GetTip(credential);

      paidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      paidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentResponse).ShouldBeFalse();
      paidHttpResponseMessage.Headers.CacheControl!.Private.ShouldBeTrue();
      string receipt = paidHttpResponseMessage.Headers.GetValues(MppHeaders.PaymentReceipt).Single();
      using (JsonDocument receiptJsonDocument = MppRail.TryDecodeJson(receipt)!)
      {
        receiptJsonDocument.RootElement.GetProperty("status").GetString().ShouldBe("success");
        receiptJsonDocument.RootElement.GetProperty("method").GetString().ShouldBe("evm");
        receiptJsonDocument.RootElement.GetProperty("reference").GetString().ShouldBe(hash);
        receiptJsonDocument.RootElement.GetProperty("challengeId").GetString().ShouldBe(mppChallenge.Id);
        receiptJsonDocument.RootElement.GetProperty("chainId").GetInt64().ShouldBe(84532);
      }

      Response? response = JsonSerializer.Deserialize<Response>(
        await paidHttpResponseMessage.Content.ReadAsStringAsync(),
        TimeWarp.Foundation.Types.ContractSerializationDefaults.JsonSerializerOptions);
      response.ShouldNotBeNull();
      response.Tip.ShouldBeTrue();

      using HttpResponseMessage replayHttpResponseMessage = await GetTip(credential);

      replayHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      replayHttpResponseMessage.Headers.Contains(MppHeaders.PaymentReceipt).ShouldBeFalse();
      PaymentAuthenticate(replayHttpResponseMessage).ShouldStartWith("Payment ");
      using var replayJsonDocument = JsonDocument.Parse(await replayHttpResponseMessage.Content.ReadAsStringAsync());
      replayJsonDocument.RootElement.GetProperty("type").GetString().ShouldBe(MppProblemTypes.VerificationFailed);
      replayJsonDocument.RootElement.GetProperty("reason").GetString().ShouldBe("payment_reference_already_used");
    }

    public static async Task Short_Transfer_Is_402_Verification_Failed()
    {
      using HttpResponseMessage challengeHttpResponseMessage = await GetTip();
      MppChallenge mppChallenge = ParseChallenge(PaymentAuthenticate(challengeHttpResponseMessage));
      string hash = "0x" + Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
      StubEvmReceiptReader.Add(Receipt(hash, "99999"));

      using HttpResponseMessage httpResponseMessage = await GetTip(MppCredential.Encode(mppChallenge, new JsonObject { ["type"] = "hash", ["hash"] = hash }));

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      using var bodyJsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
      bodyJsonDocument.RootElement.GetProperty("type").GetString().ShouldBe(MppProblemTypes.VerificationFailed);
      bodyJsonDocument.RootElement.GetProperty("reason").GetString().ShouldBe("amount_mismatch");
    }

    public static async Task OpenApi_Json_Lists_Mpp_Offers_On_Paid_Operations_Only()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/openapi.json");

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
      httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeFalse();
      JsonNode documentJsonNode = JsonNode.Parse(await httpResponseMessage.Content.ReadAsStringAsync())!;
      JsonNode versionedJsonNode = JsonNode.Parse(await httpClient.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative)))!;
      documentJsonNode["paths"]!.AsObject().Select(static pathKeyValuePair => pathKeyValuePair.Key).Order(StringComparer.Ordinal)
        .ShouldBe(versionedJsonNode["paths"]!.AsObject().Select(static pathKeyValuePair => pathKeyValuePair.Key).Order(StringComparer.Ordinal));

      List<string> offered = [];
      foreach (KeyValuePair<string, JsonNode?> pathKeyValuePair in documentJsonNode["paths"]!.AsObject())
      {
        foreach (KeyValuePair<string, JsonNode?> operationKeyValuePair in pathKeyValuePair.Value!.AsObject())
        {
          if (operationKeyValuePair.Value is not JsonObject operationJsonObject || operationJsonObject["x-payment-info"] is not JsonObject paymentInfoJsonObject)
          {
            continue;
          }

          string name = operationKeyValuePair.Key.ToUpperInvariant() + " " + pathKeyValuePair.Key;
          offered.Add(name);
          operationJsonObject["responses"]!["402"].ShouldNotBeNull(name);
          JsonObject offerJsonObject = paymentInfoJsonObject;
          offerJsonObject.ContainsKey("offers").ShouldBeFalse(name);
          offerJsonObject["intent"]!.GetValue<string>().ShouldBe("charge");
          offerJsonObject["method"]!.GetValue<string>().ShouldBe("evm");
          offerJsonObject["currency"]!.GetValue<string>().ShouldBe(EvmNetworks.BaseSepoliaUsdc);
          offerJsonObject.Select(static memberKeyValuePair => memberKeyValuePair.Key).ShouldBeSubsetOf(["intent", "method", "amount", "currency", "description"]);
          if (pathKeyValuePair.Key == "/api/tip")
          {
            offerJsonObject["amount"]!.GetValue<string>().ShouldBe("100000");
          }
        }
      }

      offered.ShouldContain("GET /api/tip");
      offered.ShouldContain("POST /api/tip");
      offered.ShouldNotContain(static name => name.Contains("/api/health", StringComparison.Ordinal) || name.Contains("/api/checkout/offers", StringComparison.Ordinal));
    }

    public static async Task ServiceUnavailable_503_Without_Any_Challenge_Given_Tip_Disabled()
    {
      TipOptions tipOptions = WebTestServerApplication.WebApplicationHost.ServiceProvider
        .GetRequiredService<Microsoft.Extensions.Options.IOptions<TipOptions>>().Value;
      tipOptions.Enabled = false;
      try
      {
        using HttpResponseMessage httpResponseMessage = await GetTip();

        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeFalse();
        httpResponseMessage.Headers.NonValidated.Contains(MppHeaders.WwwAuthenticate).ShouldBeFalse();
      }
      finally
      {
        tipOptions.Enabled = true;
      }
    }

    private static void ConfigureMpp(IServiceCollection serviceCollection)
    {
      serviceCollection.RemoveAll<IEvmReceiptReader>();
      serviceCollection.AddSingleton<IEvmReceiptReader>(StubEvmReceiptReader);
      serviceCollection.PostConfigure<TipOptions>(static tipOptions =>
      {
        tipOptions.Enabled = true;
        tipOptions.PayTo = PayTo;
        tipOptions.Price = "$0.10";
        tipOptions.Resource = "/api/tip";
        tipOptions.Network = "eip155:84532";
        tipOptions.MppSettings = new MppSettings { RpcUri = new Uri("https://rpc.example.test") };
      });
    }

    private static async Task<HttpResponseMessage> GetTip(string? paymentAuthorization = null)
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      if (paymentAuthorization is not null)
      {
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation(MppHeaders.Authorization, paymentAuthorization);
      }

      return await httpClient.GetAsync(Query.RouteTemplate);
    }

    private static string PaymentAuthenticate(HttpResponseMessage httpResponseMessage) =>
      httpResponseMessage.Headers.NonValidated[MppHeaders.WwwAuthenticate]
        .Single(static value => value.StartsWith(MppHeaders.Scheme + " ", StringComparison.Ordinal));

    private static MppChallenge ParseChallenge(string headerValue)
    {
      Dictionary<string, string> parameters = new(StringComparer.Ordinal);
      foreach (Match match in AuthParamRegex().Matches(headerValue))
      {
        parameters[match.Groups[1].Value] = Regex.Unescape(match.Groups[2].Value);
      }

      return new MppChallenge
      {
        Id = parameters["id"],
        Realm = parameters["realm"],
        Method = parameters["method"],
        Intent = parameters["intent"],
        Request = parameters["request"],
        Expires = parameters.GetValueOrDefault("expires"),
        Description = parameters.GetValueOrDefault("description"),
        Header = parameters.GetValueOrDefault("header"),
        Opaque = parameters.GetValueOrDefault("opaque"),
      };
    }

    [GeneratedRegex("(\\w+)=\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.CultureInvariant)]
    private static partial Regex AuthParamRegex();

    private static EvmTransactionReceipt Receipt(string hash, string amount) =>
      new()
      {
        TransactionHash = hash,
        ChainId = 84532,
        Succeeded = true,
        BlockNumber = 100,
        LatestBlockNumber = 100,
        BlockTimestamp = DateTimeOffset.UtcNow,
        From = Payer,
        Logs =
        [
          new EvmLog(
            EvmNetworks.BaseSepoliaUsdc,
            [EvmChargeMethod.TransferTopic, "0x000000000000000000000000" + Payer[2..], "0x000000000000000000000000" + PayTo[2..]],
            "0x" + BigInteger.Parse(amount, System.Globalization.CultureInfo.InvariantCulture).ToString("x64", System.Globalization.CultureInfo.InvariantCulture)),
        ],
      };
  }

  internal sealed class StubEvmReceiptReader : IEvmReceiptReader
  {
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, EvmTransactionReceipt> Receipts = new(StringComparer.OrdinalIgnoreCase);

    public void Add(EvmTransactionReceipt evmTransactionReceipt) => Receipts[evmTransactionReceipt.TransactionHash] = evmTransactionReceipt;

    public Task<EvmTransactionReceipt?> GetReceiptAsync(Uri rpcUri, string transactionHash, CancellationToken cancellationToken = default) =>
      Task.FromResult(Receipts.GetValueOrDefault(transactionHash));
  }

}
