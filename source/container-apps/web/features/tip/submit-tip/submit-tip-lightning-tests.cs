#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:project $(SourceDirectory)libraries/timewarp-402/timewarp-402.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);api

#region Purpose
// Real-host proof of the MPP lightning method on the tip jar: the 402 carries x402, evm, and a lightning challenge with a fresh BOLT11; the preimage pays once with a Payment-Receipt; a wallet outage still offers x402 and evm.
#endregion

#region Design
// Host: web-server with TipOptions enabled, MppSettings with a fake RPC URL (evm) and a
// LightningSettings block (a syntactically valid NWC connection, 100 sats). INwcClient is replaced
// by FakeTipLightningWallet, which issues real BOLT11 strings (bech32, p and x fields) and keeps
// each preimage, so no relay or wallet is reached. The test pays by reading the preimage for the
// challenge's payment hash, which is what a Lightning client learns by paying the invoice. The
// wallet's Down switch makes make_invoice throw, as an unreachable relay does. The NWC client's
// own protocol (signing, NIP-44 and NIP-04, relays) is covered by tests/libraries/timewarp-402-tests.
// SubmitTipLightningCap_Given_ (task 609) boots its own host with AbuseRateLimitOptions enabled and
// a LightningInvoice window of 2, after the test host's Enabled=false. One ordered test spends the
// window: a paid retry in between makes no invoice and leaves the second unpaid call its lightning
// challenge, and the third unpaid call is still a 402 with x402 and evm but no lightning. Discovery
// keeps the lightning offer and makes no invoice. The window and concurrency limits themselves are
// LightningInvoiceLimiter's host-free tests in web-server-integration-tests.
// Discovery shape (task 612): two methods on the tip are the draft-01 offers form, with nothing
// beside offers (the shorthand would drop a method).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Tip
{

  using System.Collections.Concurrent;
  using System.Globalization;
  using System.Net;
  using System.Security.Cryptography;
  using System.Text;
  using System.Text.Json;
  using System.Text.Json.Nodes;
  using System.Text.RegularExpressions;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.DependencyInjection.Extensions;
  using Shouldly;
  using TimeWarp.Architecture.Abuse;
  using TimeWarp.Architecture.Features.Tip.Application;
  using TimeWarp.Architecture.Payment;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Jaribu;
  using TimeWarp.X402;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Tip.SubmitTip;

  [TestTag("Integration")]
  internal partial class SubmitTipLightning_Given_
  {
    private const string PayTo = "0x000000000000000000000000000000000000dEaD";

    private const string NwcConnectionString =
      "nostr+walletconnect://79be667ef9dcbbac55a06295ce870b07029bfcdb2dce28d959f2815b16f81798?relay=wss%3A%2F%2Frelay.example.test&secret=2222222222222222222222222222222222222222222222222222222222222222";

    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
    private static readonly FakeTipLightningWallet FakeTipLightningWallet = new();

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SubmitTipLightning_Given_>();

    public static async Task SetupOnce()
    {
#if(api)
      HostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureWeb: ConfigureLightning);
#else
      HostGraph = await HostGraphFactory.CreateWebAsync(configureWeb: ConfigureLightning);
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

    public static async Task PaymentRequired_402_Carries_X402_Evm_And_Lightning_Challenges()
    {
      using HttpResponseMessage httpResponseMessage = await GetTip();

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
      PaymentAuthenticates(httpResponseMessage).Select(static value => ParseChallenge(value).Method).ShouldBe(["evm", "lightning"]);

      MppChallenge mppChallenge = LightningChallenge(httpResponseMessage);
      using JsonDocument requestJsonDocument = MppRail.TryDecodeJson(mppChallenge.Request)!;
      JsonElement requestJsonElement = requestJsonDocument.RootElement;
      requestJsonElement.GetProperty("amount").GetString().ShouldBe("100");
      requestJsonElement.GetProperty("currency").GetString().ShouldBe("sat");
      JsonElement methodDetailsJsonElement = requestJsonElement.GetProperty("methodDetails");
      methodDetailsJsonElement.GetProperty("network").GetString().ShouldBe("mainnet");
      Bolt11Invoice bolt11Invoice = Bolt11Invoice.TryParse(methodDetailsJsonElement.GetProperty("invoice").GetString()).ShouldNotBeNull();
      bolt11Invoice.AmountMsats.ShouldBe(100_000);
      bolt11Invoice.PaymentHash.ShouldBe(methodDetailsJsonElement.GetProperty("paymentHash").GetString());
    }

    public static async Task Ok_With_Payment_Receipt_Given_Preimage_Then_Replay_Is_402()
    {
      using HttpResponseMessage challengeHttpResponseMessage = await GetTip();
      MppChallenge mppChallenge = LightningChallenge(challengeHttpResponseMessage);
      string paymentHash = PaymentHash(mppChallenge);
      string credential = MppCredential.Encode(mppChallenge, new JsonObject { ["preimage"] = FakeTipLightningWallet.Preimages[paymentHash] });

      using HttpResponseMessage paidHttpResponseMessage = await GetTip(credential);

      paidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      paidHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentResponse).ShouldBeFalse();
      string receipt = paidHttpResponseMessage.Headers.GetValues(MppHeaders.PaymentReceipt).Single();
      using (JsonDocument receiptJsonDocument = MppRail.TryDecodeJson(receipt)!)
      {
        receiptJsonDocument.RootElement.GetProperty("method").GetString().ShouldBe("lightning");
        receiptJsonDocument.RootElement.GetProperty("reference").GetString().ShouldBe(paymentHash);
        receiptJsonDocument.RootElement.GetProperty("challengeId").GetString().ShouldBe(mppChallenge.Id);
        receiptJsonDocument.RootElement.GetProperty("status").GetString().ShouldBe("success");
      }

      Response? response = JsonSerializer.Deserialize<Response>(
        await paidHttpResponseMessage.Content.ReadAsStringAsync(),
        TimeWarp.Foundation.Types.ContractSerializationDefaults.JsonSerializerOptions);
      response.ShouldNotBeNull();
      response.Tip.ShouldBeTrue();

      using HttpResponseMessage replayHttpResponseMessage = await GetTip(credential);

      replayHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      using var replayJsonDocument = JsonDocument.Parse(await replayHttpResponseMessage.Content.ReadAsStringAsync());
      replayJsonDocument.RootElement.GetProperty("type").GetString().ShouldBe(MppProblemTypes.VerificationFailed);
      replayJsonDocument.RootElement.GetProperty("reason").GetString().ShouldBe("payment_reference_already_used");
    }

    public static async Task Wrong_Preimage_Is_402_Invalid_Preimage()
    {
      using HttpResponseMessage challengeHttpResponseMessage = await GetTip();
      MppChallenge mppChallenge = LightningChallenge(challengeHttpResponseMessage);

      using HttpResponseMessage httpResponseMessage = await GetTip(MppCredential.Encode(mppChallenge, new JsonObject { ["preimage"] = new string('c', 64) }));

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      using var bodyJsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
      bodyJsonDocument.RootElement.GetProperty("type").GetString().ShouldBe(MppProblemTypes.LightningInvalidPreimage);
      PaymentAuthenticates(httpResponseMessage).Count.ShouldBe(2);
    }

    public static async Task Wallet_Down_402_Still_Offers_X402_And_Evm()
    {
      FakeTipLightningWallet.Down = true;
      try
      {
        using HttpResponseMessage httpResponseMessage = await GetTip();

        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
        httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
        PaymentAuthenticates(httpResponseMessage).Select(static value => ParseChallenge(value).Method).ShouldBe(["evm"]);
      }
      finally
      {
        FakeTipLightningWallet.Down = false;
      }
    }

    public static async Task OpenApi_Json_Lists_Lightning_Offer_On_Tip()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      int invoicesBefore = FakeTipLightningWallet.Preimages.Count;

      JsonNode documentJsonNode = JsonNode.Parse(await httpClient.GetStringAsync(new Uri("/openapi.json", UriKind.Relative)))!;

      JsonObject paymentInfoJsonObject = documentJsonNode["paths"]!["/api/tip"]!["get"]!["x-payment-info"]!.AsObject();
      paymentInfoJsonObject.Select(static memberKeyValuePair => memberKeyValuePair.Key).ShouldBe(["offers"]);
      JsonArray offersJsonArray = paymentInfoJsonObject["offers"]!.AsArray();
      offersJsonArray.Select(static offerJsonNode => offerJsonNode!["method"]!.GetValue<string>()).ShouldBe(["evm", "lightning"]);
      JsonObject lightningOfferJsonObject = offersJsonArray[1]!.AsObject();
      lightningOfferJsonObject["intent"]!.GetValue<string>().ShouldBe("charge");
      lightningOfferJsonObject["amount"]!.GetValue<string>().ShouldBe("100");
      lightningOfferJsonObject["currency"]!.GetValue<string>().ShouldBe("sat");
      FakeTipLightningWallet.Preimages.Count.ShouldBe(invoicesBefore);
    }

    private static void ConfigureLightning(IServiceCollection serviceCollection)
    {
      serviceCollection.RemoveAll<INwcClient>();
      serviceCollection.AddSingleton<INwcClient>(FakeTipLightningWallet);
      serviceCollection.PostConfigure<TipOptions>(static tipOptions =>
      {
        tipOptions.Enabled = true;
        tipOptions.PayTo = PayTo;
        tipOptions.Price = "$0.10";
        tipOptions.Resource = "/api/tip";
        tipOptions.Network = "eip155:84532";
        tipOptions.MppSettings = new MppSettings
        {
          RpcUri = new Uri("https://rpc.example.test"),
          LightningSettings = new LightningSettings { NwcConnection = NwcConnectionString, PriceSats = 100 },
        };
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

    internal static List<string> PaymentAuthenticates(HttpResponseMessage httpResponseMessage) =>
      [.. httpResponseMessage.Headers.NonValidated[MppHeaders.WwwAuthenticate].Where(static value => value.StartsWith(MppHeaders.Scheme + " ", StringComparison.Ordinal))];

    internal static MppChallenge LightningChallenge(HttpResponseMessage httpResponseMessage) =>
      PaymentAuthenticates(httpResponseMessage).Select(ParseChallenge).Single(static mppChallenge => mppChallenge.Method == "lightning");

    private static string PaymentHash(MppChallenge mppChallenge)
    {
      using JsonDocument requestJsonDocument = MppRail.TryDecodeJson(mppChallenge.Request)!;
      return requestJsonDocument.RootElement.GetProperty("methodDetails").GetProperty("paymentHash").GetString()!;
    }

    internal static MppChallenge ParseChallenge(string headerValue)
    {
      Dictionary<string, string> parameters = new(StringComparer.Ordinal);
      foreach (Match match in LightningAuthParamRegex().Matches(headerValue))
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
    private static partial Regex LightningAuthParamRegex();
  }

  [TestTag("Integration")]
  internal class SubmitTipLightningCap_Given_
  {
    private const string PayTo = "0x000000000000000000000000000000000000dEaD";

    private const string NwcConnectionString =
      "nostr+walletconnect://79be667ef9dcbbac55a06295ce870b07029bfcdb2dce28d959f2815b16f81798?relay=wss%3A%2F%2Frelay.example.test&secret=2222222222222222222222222222222222222222222222222222222222222222";

    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
    private static readonly FakeTipLightningWallet FakeTipLightningWallet = new();

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SubmitTipLightningCap_Given_>();

    public static async Task SetupOnce()
    {
#if(api)
      HostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureWeb: ConfigureCappedLightning);
#else
      HostGraph = await HostGraphFactory.CreateWebAsync(configureWeb: ConfigureCappedLightning);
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

    public static async Task Window_Full_Drops_Lightning_Only_And_A_Paying_Retry_Does_Not_Count()
    {
      using HttpResponseMessage firstHttpResponseMessage = await GetTip();
      SubmitTipLightning_Given_.PaymentAuthenticates(firstHttpResponseMessage)
        .Select(static value => SubmitTipLightning_Given_.ParseChallenge(value).Method).ShouldBe(["evm", "lightning"]);
      MppChallenge mppChallenge = SubmitTipLightning_Given_.LightningChallenge(firstHttpResponseMessage);
      using JsonDocument requestJsonDocument = MppRail.TryDecodeJson(mppChallenge.Request)!;
      string paymentHash = requestJsonDocument.RootElement.GetProperty("methodDetails").GetProperty("paymentHash").GetString()!;
      int invoicesBeforePayment = FakeTipLightningWallet.Preimages.Count;

      using HttpResponseMessage paidHttpResponseMessage = await GetTip(
        MppCredential.Encode(mppChallenge, new JsonObject { ["preimage"] = FakeTipLightningWallet.Preimages[paymentHash] }));

      paidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      FakeTipLightningWallet.Preimages.Count.ShouldBe(invoicesBeforePayment);

      using HttpResponseMessage secondHttpResponseMessage = await GetTip();
      SubmitTipLightning_Given_.PaymentAuthenticates(secondHttpResponseMessage)
        .Select(static value => SubmitTipLightning_Given_.ParseChallenge(value).Method).ShouldBe(["evm", "lightning"]);

      using HttpResponseMessage thirdHttpResponseMessage = await GetTip();

      thirdHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      thirdHttpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
      SubmitTipLightning_Given_.PaymentAuthenticates(thirdHttpResponseMessage)
        .Select(static value => SubmitTipLightning_Given_.ParseChallenge(value).Method).ShouldBe(["evm"]);
      FakeTipLightningWallet.Preimages.Count.ShouldBe(2);
    }

    public static async Task OpenApi_Json_Keeps_The_Lightning_Offer_Under_The_Cap()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      int invoicesBefore = FakeTipLightningWallet.Preimages.Count;

      JsonNode documentJsonNode = JsonNode.Parse(await httpClient.GetStringAsync(new Uri("/openapi.json", UriKind.Relative)))!;

      JsonArray offersJsonArray = documentJsonNode["paths"]!["/api/tip"]!["get"]!["x-payment-info"]!["offers"]!.AsArray();
      offersJsonArray.Select(static offerJsonNode => offerJsonNode!["method"]!.GetValue<string>()).ShouldBe(["evm", "lightning"]);
      FakeTipLightningWallet.Preimages.Count.ShouldBe(invoicesBefore);
    }

    private static void ConfigureCappedLightning(IServiceCollection serviceCollection)
    {
      serviceCollection.RemoveAll<INwcClient>();
      serviceCollection.AddSingleton<INwcClient>(FakeTipLightningWallet);
      serviceCollection.PostConfigure<AbuseRateLimitOptions>(static abuseRateLimitOptions =>
      {
        abuseRateLimitOptions.Enabled = true;
        abuseRateLimitOptions.LightningInvoiceLimitOptions = new LightningInvoiceLimitOptions
        {
          PermitLimit = 2,
          WindowSeconds = 600,
          ConcurrencyLimit = 4,
        };
      });
      serviceCollection.PostConfigure<TipOptions>(static tipOptions =>
      {
        tipOptions.Enabled = true;
        tipOptions.PayTo = PayTo;
        tipOptions.Price = "$0.10";
        tipOptions.Resource = "/api/tip";
        tipOptions.Network = "eip155:84532";
        tipOptions.MppSettings = new MppSettings
        {
          RpcUri = new Uri("https://rpc.example.test"),
          LightningSettings = new LightningSettings { NwcConnection = NwcConnectionString, PriceSats = 100 },
        };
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
  }

  internal sealed class FakeTipLightningWallet : INwcClient
  {
    private const string Charset = "qpzry9x8gf2tvdw0s3jn54khce6mua7l";

    public bool Down { get; set; }

    public ConcurrentDictionary<string, string> Preimages { get; } = new(StringComparer.Ordinal);

    public Task<NwcInvoice> MakeInvoiceAsync(NwcConnection nwcConnection, NwcMakeInvoiceRequest nwcMakeInvoiceRequest, CancellationToken cancellationToken = default)
    {
      if (Down)
      {
        throw new NwcException(NwcException.RelayUnavailable, "NWC make_invoice failed on every relay: relay.example.test RELAY_UNAVAILABLE.", fromWallet: false);
      }

      byte[] preimage = RandomNumberGenerator.GetBytes(32);
      byte[] paymentHash = SHA256.HashData(preimage);
      DateTimeOffset now = DateTimeOffset.UtcNow;
      string invoice = Encode(nwcMakeInvoiceRequest.AmountMsats, paymentHash, now, (long)nwcMakeInvoiceRequest.Expiry.TotalSeconds);
      string paymentHashHex = Convert.ToHexStringLower(paymentHash);
      Preimages[paymentHashHex] = Convert.ToHexStringLower(preimage);
      return Task.FromResult(new NwcInvoice(invoice, paymentHashHex, nwcMakeInvoiceRequest.AmountMsats, now + nwcMakeInvoiceRequest.Expiry));
    }

    public Task<NwcInvoiceLookup> LookupInvoiceAsync(NwcConnection nwcConnection, string paymentHash, CancellationToken cancellationToken = default) =>
      Task.FromResult(new NwcInvoiceLookup(paymentHash, null, null, "pending", null, null, null));

    private static string Encode(long amountMsats, byte[] paymentHash, DateTimeOffset timestamp, long expirySeconds)
    {
      string humanReadablePart = "lnbc" + (amountMsats / 100).ToString(CultureInfo.InvariantCulture) + "n";
      List<byte> words = [.. ToWords(timestamp.ToUnixTimeSeconds(), 7), 1, 1, 20, .. ToWordsFromBytes(paymentHash), 6, 0, 4, .. ToWords(expirySeconds, 4)];
      words.AddRange(new byte[104]);
      List<byte> checksumValues = [.. humanReadablePart.Select(static character => (byte)(character >> 5)), 0, .. humanReadablePart.Select(static character => (byte)(character & 31)), .. words, 0, 0, 0, 0, 0, 0];
      uint polyMod = PolyMod(checksumValues) ^ 1;
      StringBuilder stringBuilder = new(humanReadablePart + "1");
      foreach (byte word in words)
      {
        stringBuilder.Append(Charset[word]);
      }

      for (int index = 0; index < 6; index++)
      {
        stringBuilder.Append(Charset[(int)((polyMod >> (5 * (5 - index))) & 31)]);
      }

      return stringBuilder.ToString();
    }

    private static byte[] ToWords(long value, int count)
    {
      byte[] words = new byte[count];
      for (int index = count - 1; index >= 0; index--)
      {
        words[index] = (byte)(value & 31);
        value >>= 5;
      }

      return words;
    }

    private static List<byte> ToWordsFromBytes(byte[] bytes)
    {
      List<byte> words = [];
      int accumulator = 0;
      int bits = 0;
      foreach (byte value in bytes)
      {
        accumulator = ((accumulator << 8) | value) & 0xfff;
        bits += 8;
        while (bits >= 5)
        {
          bits -= 5;
          words.Add((byte)((accumulator >> bits) & 31));
        }
      }

      words.Add((byte)((accumulator << (5 - bits)) & 31));
      return words;
    }

    private static uint PolyMod(List<byte> values)
    {
      uint[] generators = [0x3b6a57b2, 0x26508e6d, 0x1ea119fa, 0x3d4233dd, 0x2a1462b3];
      uint checksum = 1;
      foreach (byte value in values)
      {
        uint top = checksum >> 25;
        checksum = ((checksum & 0x1ffffff) << 5) ^ value;
        for (int index = 0; index < 5; index++)
        {
          if (((top >> index) & 1) == 1)
          {
            checksum ^= generators[index];
          }
        }
      }

      return checksum;
    }
  }

}
