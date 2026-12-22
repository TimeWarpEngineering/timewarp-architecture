#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:project $(SourceDirectory)libraries/timewarp-402/timewarp-402.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);api

#region Purpose
// Real-host proof of Lightning over x402 on the tip jar: the 402 offers the bip122 exact accept beside USDC with the Bazaar declaration, and a paid invoice settles once through lookup_invoice.
#endregion

#region Design
// Task 309. Host: web-server with TipOptions enabled, TipOptions:LightningSettings (the x402 rail,
// a syntactically valid NWC connection, 100 sats) and no MppSettings, so PAYMENT-REQUIRED carries
// the eip155 and bip122 accepts and no WWW-Authenticate: Payment goes out. INwcClient is replaced
// by FakeTipExactWallet, which issues real BOLT11 strings and answers lookup_invoice from the
// invoices it issued, pending until Pay marks one settled (what the payer's Lightning payment does);
// an unknown hash is NOT_FOUND. The scheme's refusal reasons one by one are the host-free
// LightningExact_ tests in tests/libraries/timewarp-402-tests; this file proves the wiring: DI,
// the tip handler's thank-you for the Lightning rail, the shared consume-once store, and the
// Bazaar extension for GET and POST.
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
  internal class SubmitTipLightningX402_Given_
  {
    private const string PayTo = "0x000000000000000000000000000000000000dEaD";

    private const string Bip122Mainnet = "bip122:000000000019d6689c085ae165831e93";

    private const string NwcConnectionString =
      "nostr+walletconnect://79be667ef9dcbbac55a06295ce870b07029bfcdb2dce28d959f2815b16f81798?relay=wss%3A%2F%2Frelay.example.test&secret=2222222222222222222222222222222222222222222222222222222222222222";

    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
    private static readonly FakeTipExactWallet FakeTipExactWallet = new();

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SubmitTipLightningX402_Given_>();

    public static async Task SetupOnce()
    {
#if(api)
      HostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureWeb: ConfigureX402Lightning);
#else
      HostGraph = await HostGraphFactory.CreateWebAsync(configureWeb: ConfigureX402Lightning);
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

    public static async Task PaymentRequired_Offers_Bip122_Exact_Beside_Usdc_With_Bazaar()
    {
      using HttpResponseMessage httpResponseMessage = await SendTip(HttpMethod.Get);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      httpResponseMessage.Headers.Contains(MppHeaders.WwwAuthenticate).ShouldBeFalse();
      JsonNode paymentRequiredJsonNode = PaymentRequired(httpResponseMessage);
      JsonArray acceptsJsonArray = paymentRequiredJsonNode["accepts"]!.AsArray();
      acceptsJsonArray.Select(static acceptJsonNode => acceptJsonNode!["network"]!.GetValue<string>()).ShouldBe(["eip155:84532", Bip122Mainnet]);
      JsonNode lightningAcceptJsonNode = acceptsJsonArray[1]!;
      lightningAcceptJsonNode["scheme"]!.GetValue<string>().ShouldBe("exact");
      lightningAcceptJsonNode["amount"]!.GetValue<string>().ShouldBe("100000");
      lightningAcceptJsonNode["asset"]!.GetValue<string>().ShouldBe("BTC");
      lightningAcceptJsonNode["extra"]!["paymentMethod"]!.GetValue<string>().ShouldBe("lightning");
      Bolt11Invoice bolt11Invoice = Bolt11Invoice.TryParse(lightningAcceptJsonNode["extra"]!["invoice"]!.GetValue<string>()).ShouldNotBeNull();
      bolt11Invoice.AmountMsats.ShouldBe(100_000);
      FakeTipExactWallet.NwcInvoices.ContainsKey(bolt11Invoice.PaymentHash).ShouldBeTrue();

      paymentRequiredJsonNode["resource"]!["url"]!.GetValue<string>().ShouldEndWith("/api/tip");
      paymentRequiredJsonNode["resource"]!["url"]!.GetValue<string>().ShouldStartWith("http");
      JsonNode bazaarJsonNode = paymentRequiredJsonNode["extensions"]!["bazaar"]!;
      bazaarJsonNode["info"]!["input"]!["type"]!.GetValue<string>().ShouldBe("http");
      bazaarJsonNode["info"]!["input"]!["method"]!.GetValue<string>().ShouldBe("GET");
      bazaarJsonNode["info"]!["output"]!["example"]!["tip"]!.GetValue<bool>().ShouldBeTrue();
      bazaarJsonNode["schema"]!["properties"]!["input"]!["properties"]!["method"]!["enum"]![0]!.GetValue<string>().ShouldBe("GET");
    }

    public static async Task Post_402_Declares_A_Bazaar_Json_Body()
    {
      using HttpResponseMessage httpResponseMessage = await SendTip(HttpMethod.Post);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      JsonNode inputJsonNode = PaymentRequired(httpResponseMessage)["extensions"]!["bazaar"]!["info"]!["input"]!;
      inputJsonNode["method"]!.GetValue<string>().ShouldBe("POST");
      inputJsonNode["bodyType"]!.GetValue<string>().ShouldBe("json");
    }

    public static async Task Paid_Invoice_Settles_Through_Lookup_Invoice_Then_Replay_Is_402()
    {
      using HttpResponseMessage challengeHttpResponseMessage = await SendTip(HttpMethod.Get);
      JsonNode lightningAcceptJsonNode = PaymentRequired(challengeHttpResponseMessage)["accepts"]![1]!;
      string invoice = lightningAcceptJsonNode["extra"]!["invoice"]!.GetValue<string>();
      string paymentHash = Bolt11Invoice.TryParse(invoice)!.PaymentHash;
      FakeTipExactWallet.Pay(paymentHash);
      string signature = Signature(lightningAcceptJsonNode, invoice);

      using HttpResponseMessage paidHttpResponseMessage = await SendTip(HttpMethod.Get, signature);

      paidHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string paymentResponseHeader = paidHttpResponseMessage.Headers.GetValues(PaymentHeaders.PaymentResponse).Single();
      using (var paymentResponseJsonDocument = JsonDocument.Parse(PaymentChallengeBuilder.TryDecodeHeaderPayload(paymentResponseHeader)!))
      {
        paymentResponseJsonDocument.RootElement.GetProperty("transaction").GetString().ShouldBe(paymentHash);
        paymentResponseJsonDocument.RootElement.GetProperty("network").GetString().ShouldBe(Bip122Mainnet);
      }

      Response? response = JsonSerializer.Deserialize<Response>(
        await paidHttpResponseMessage.Content.ReadAsStringAsync(),
        TimeWarp.Foundation.Types.ContractSerializationDefaults.JsonSerializerOptions);
      response.ShouldNotBeNull();
      response.Amount.ShouldBe("100 sats");
      response.Network.ShouldBe(Bip122Mainnet);

      using HttpResponseMessage replayHttpResponseMessage = await SendTip(HttpMethod.Get, signature);

      replayHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      using var replayJsonDocument = JsonDocument.Parse(await replayHttpResponseMessage.Content.ReadAsStringAsync());
      replayJsonDocument.RootElement.GetProperty("reason").GetString().ShouldBe("payment_reference_already_used");
    }

    public static async Task Unpaid_Invoice_Is_402_Payment_Not_Received()
    {
      using HttpResponseMessage challengeHttpResponseMessage = await SendTip(HttpMethod.Get);
      JsonNode lightningAcceptJsonNode = PaymentRequired(challengeHttpResponseMessage)["accepts"]![1]!;
      string invoice = lightningAcceptJsonNode["extra"]!["invoice"]!.GetValue<string>();

      using HttpResponseMessage httpResponseMessage = await SendTip(HttpMethod.Get, Signature(lightningAcceptJsonNode, invoice));

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      using var bodyJsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
      bodyJsonDocument.RootElement.GetProperty("reason").GetString().ShouldBe("payment_not_received");
    }

    private static void ConfigureX402Lightning(IServiceCollection serviceCollection)
    {
      serviceCollection.RemoveAll<INwcClient>();
      serviceCollection.AddSingleton<INwcClient>(FakeTipExactWallet);
      serviceCollection.PostConfigure<TipOptions>(static tipOptions =>
      {
        tipOptions.Enabled = true;
        tipOptions.PayTo = PayTo;
        tipOptions.Price = "$0.10";
        tipOptions.Resource = "/api/tip";
        tipOptions.Network = "eip155:84532";
        tipOptions.MppSettings = new MppSettings();
        tipOptions.LightningSettings = new LightningSettings { NwcConnection = NwcConnectionString, PriceSats = 100 };
      });
    }

    private static JsonNode PaymentRequired(HttpResponseMessage httpResponseMessage) =>
      JsonNode.Parse(PaymentChallengeBuilder.TryDecodeHeaderPayload(httpResponseMessage.Headers.GetValues(PaymentHeaders.PaymentRequired).Single())!)!;

    private static string Signature(JsonNode acceptJsonNode, string invoice)
    {
      JsonObject signatureJsonObject = new()
      {
        ["x402Version"] = 2,
        ["accepted"] = acceptJsonNode.DeepClone(),
        ["payload"] = new JsonObject { ["invoice"] = invoice },
      };
      return Convert.ToBase64String(Encoding.UTF8.GetBytes(signatureJsonObject.ToJsonString()));
    }

    private static async Task<HttpResponseMessage> SendTip(HttpMethod httpMethod, string? paymentSignature = null)
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using HttpRequestMessage httpRequestMessage = new(httpMethod, Query.RouteTemplate);
      if (paymentSignature is not null)
      {
        httpRequestMessage.Headers.TryAddWithoutValidation(PaymentHeaders.PaymentSignature, paymentSignature);
      }

      return await httpClient.SendAsync(httpRequestMessage);
    }
  }

  internal sealed class FakeTipExactWallet : INwcClient
  {
    private const string Charset = "qpzry9x8gf2tvdw0s3jn54khce6mua7l";

    public ConcurrentDictionary<string, NwcInvoice> NwcInvoices { get; } = new(StringComparer.Ordinal);

    public ConcurrentDictionary<string, DateTimeOffset> SettledAt { get; } = new(StringComparer.Ordinal);

    public void Pay(string paymentHash) => SettledAt[paymentHash] = DateTimeOffset.UtcNow;

    public Task<NwcInvoice> MakeInvoiceAsync(NwcConnection nwcConnection, NwcMakeInvoiceRequest nwcMakeInvoiceRequest, CancellationToken cancellationToken = default)
    {
      byte[] paymentHash = SHA256.HashData(RandomNumberGenerator.GetBytes(32));
      DateTimeOffset now = DateTimeOffset.UtcNow;
      string invoice = Encode(nwcMakeInvoiceRequest.AmountMsats, paymentHash, now, (long)nwcMakeInvoiceRequest.Expiry.TotalSeconds);
      string paymentHashHex = Convert.ToHexStringLower(paymentHash);
      NwcInvoice nwcInvoice = new(invoice, paymentHashHex, nwcMakeInvoiceRequest.AmountMsats, now + nwcMakeInvoiceRequest.Expiry);
      NwcInvoices[paymentHashHex] = nwcInvoice;
      return Task.FromResult(nwcInvoice);
    }

    public Task<NwcInvoiceLookup> LookupInvoiceAsync(NwcConnection nwcConnection, string paymentHash, CancellationToken cancellationToken = default)
    {
      if (!NwcInvoices.TryGetValue(paymentHash, out NwcInvoice? nwcInvoice))
      {
        throw new NwcException("NOT_FOUND", "invoice not found", fromWallet: true);
      }

      DateTimeOffset? settledAt = SettledAt.TryGetValue(paymentHash, out DateTimeOffset settled) ? settled : null;
      return Task.FromResult(new NwcInvoiceLookup(
        paymentHash,
        nwcInvoice.Invoice,
        nwcInvoice.AmountMsats,
        settledAt is null ? "pending" : "settled",
        settledAt,
        Preimage: null,
        nwcInvoice.ExpiresAt));
    }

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
