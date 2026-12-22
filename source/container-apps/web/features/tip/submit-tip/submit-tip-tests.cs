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
// Real-host proof: disabled → 503 tips_disabled; enabled unpaid → 402; mock settle → 200 thank-you;
// discovery alias /api → same 402; free/discovery routes never 402 while tip is enabled.
#endregion

#region Design
// Host: web-server. configureWeb replaces IFacilitatorClient with an in-test mock so settle never
// hits the network. TipOptions are PostConfigured per test scenario (enabled vs disabled).
// Anonymous: no agent bearer. C-create HostGraphFactory per class; isolated HttpClient per call.
// Distinct from metered: no ledger debit, no agent scope.
// 104-020: alias + free-route regression share this host (tip enabled) so scanners/docs claims hold.
// ApiHealth_Should_ReturnPlaintextStatus uses this same host: it is the web-server that maps
// /api/health, which the OpenAPI health operation describes.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Tip
{

  using System.Net;
  using System.Text.Json;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.DependencyInjection.Extensions;
  using Shouldly;
  using TimeWarp.Architecture.Features.Tip.Application;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Jaribu;
  using TimeWarp.X402;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Tip.SubmitTip;

  [TestTag("Integration")]
  internal class SubmitTipEndpoint_Given_
  {
    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;
    private static MockFacilitatorClient MockFacilitatorClient = null!;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<SubmitTipEndpoint_Given_>();

    public static async Task SetupOnce()
    {
      MockFacilitatorClient = new MockFacilitatorClient();
#if(api)
      HostGraph = await HostGraphFactory.CreateWebWithApiAsync(
        configureWeb: serviceCollection => ReplaceFacilitator(serviceCollection, MockFacilitatorClient, enableTip: true));
#else
      HostGraph = await HostGraphFactory.CreateWebAsync(
        configureWeb: serviceCollection => ReplaceFacilitator(serviceCollection, MockFacilitatorClient, enableTip: true));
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

    public static async Task PaymentRequired_402_Given_Enabled_And_No_Signature_Get()
    {
      MockFacilitatorClient.Reset();
      ForceTipEnabled(true);

      using HttpResponseMessage httpResponseMessage = await GetTip();

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
      string challenge = httpResponseMessage.Headers.GetValues(PaymentHeaders.PaymentRequired).Single();
      challenge.ShouldNotBeNullOrWhiteSpace();
      string? json = PaymentChallengeBuilder.TryDecodeHeaderPayload(challenge);
      json.ShouldNotBeNull();
      json.ShouldContain("api/tip");
      MockFacilitatorClient.VerifyCalls.ShouldBe(0);
    }

    public static async Task PaymentRequired_402_Given_Enabled_And_No_Signature_Post()
    {
      MockFacilitatorClient.Reset();
      ForceTipEnabled(true);

      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(
        SubmitTipPost.Command.RouteTemplate,
        content: null);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
    }

    public static async Task PaymentRequired_402_Given_Discovery_Alias_Bare_Api()
    {
      MockFacilitatorClient.Reset();
      ForceTipEnabled(true);

      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/api");

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.PaymentRequired);
      httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeTrue();
      string challenge = httpResponseMessage.Headers.GetValues(PaymentHeaders.PaymentRequired).Single();
      string? json = PaymentChallengeBuilder.TryDecodeHeaderPayload(challenge);
      json.ShouldNotBeNull();
      json.ShouldContain("api/tip");
      MockFacilitatorClient.VerifyCalls.ShouldBe(0);
    }

    public static async Task Free_Discovery_Routes_Never_402_While_Tip_Enabled()
    {
      MockFacilitatorClient.Reset();
      ForceTipEnabled(true);

      string[] freePaths =
      [
        "/",
        "/llms.txt",
        "/auth.md",
        "/api/health",
        "/openapi/v1.json",
        "/openapi.json",
        "/index.md",
      ];

      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      foreach (string path in freePaths)
      {
        using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(path);
        httpResponseMessage.StatusCode.ShouldNotBe(
          HttpStatusCode.PaymentRequired,
          customMessage: $"{path} must not return 402 when tip is enabled");
        httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeFalse(
          customMessage: $"{path} must not carry PAYMENT-REQUIRED");
      }
    }

    public static async Task ApiHealth_Should_ReturnPlaintextStatus()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/api/health");
      string body = (await httpResponseMessage.Content.ReadAsStringAsync()).Trim();

      httpResponseMessage.Content.Headers.ContentType.ShouldNotBeNull();
      httpResponseMessage.Content.Headers.ContentType!.MediaType.ShouldBe("text/plain");
      (body is "Healthy" or "Degraded" or "Unhealthy").ShouldBeTrue(body);
      if (body == "Unhealthy")
      {
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
      }
      else
      {
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      }
    }

    public static async Task ServiceUnavailable_503_Given_Tips_Disabled()
    {
      MockFacilitatorClient.Reset();
      ForceTipEnabled(false);

      using HttpResponseMessage httpResponseMessage = await GetTip();

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
      httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentRequired).ShouldBeFalse();
      httpResponseMessage.Headers.NonValidated.Contains(MppHeaders.WwwAuthenticate).ShouldBeFalse();
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      body.ShouldContain("tips_disabled");
    }

    public static async Task Ok_ThankYou_Given_Valid_Payment_Signature_With_Mock_Facilitator()
    {
      MockFacilitatorClient.Reset();
      ForceTipEnabled(true);
      MockFacilitatorClient.FacilitatorVerifyResult = new FacilitatorVerifyResult { IsValid = true };
      MockFacilitatorClient.FacilitatorSettleResult = new FacilitatorSettleResult
      {
        Success = true,
        Transaction = $"0xtip-{Guid.NewGuid():N}",
        Network = "eip155:84532",
        Payer = "0x000000000000000000000000000000000000dEaD",
      };

      string signature = PaymentChallengeBuilder.EncodeHeaderPayload(new { x402Version = 2, scheme = "exact" });
      using HttpResponseMessage httpResponseMessage = await GetTip(signature);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      httpResponseMessage.Headers.Contains(PaymentHeaders.PaymentResponse).ShouldBeTrue();
      string body = await httpResponseMessage.Content.ReadAsStringAsync();
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(body, ContractSerializationDefaults.JsonSerializerOptions);
      parsedResponse.ShouldNotBeNull();
      parsedResponse.Tip.ShouldBeTrue();
      parsedResponse.Message.ShouldContain("Thank you");
      parsedResponse.Amount.ShouldBe("$0.10");
      MockFacilitatorClient.VerifyCalls.ShouldBe(1);
      MockFacilitatorClient.SettleCalls.ShouldBe(1);
    }

    private static void ReplaceFacilitator(
      IServiceCollection serviceCollection,
      MockFacilitatorClient mockFacilitatorClient,
      bool enableTip)
    {
      serviceCollection.RemoveAll<IFacilitatorClient>();
      serviceCollection.AddSingleton<IFacilitatorClient>(mockFacilitatorClient);
      serviceCollection.PostConfigure<TipOptions>(tipOptions =>
      {
        tipOptions.Enabled = enableTip;
        tipOptions.PayTo = "0x000000000000000000000000000000000000dEaD";
        tipOptions.Price = "$0.10";
        tipOptions.Resource = "/api/tip";
        tipOptions.Network = "eip155:84532";
        tipOptions.FacilitatorBase = FacilitatorUrls.X402Org;
        tipOptions.RequiresFacilitatorAuth = false;
        tipOptions.HasFacilitatorAuth = false;
      });
    }

    private static void ForceTipEnabled(bool enabled)
    {
      Microsoft.Extensions.Options.IOptions<TipOptions> options =
        WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<TipOptions>>();
      TipOptions valueTipOptions = options.Value;
      valueTipOptions.Enabled = enabled;
      if (enabled)
      {
        valueTipOptions.PayTo = "0x000000000000000000000000000000000000dEaD";
      }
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

      return await httpClient.GetAsync(Query.RouteTemplate);
    }
  }

  [TestTag("Unit")]
  internal class TipDiscoveryAlias_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<TipDiscoveryAlias_Given_>();

    public static Task Recognizes_Bare_Api_And_Trailing_Slash()
    {
      TipDiscoveryAlias.IsAliasPath(new Microsoft.AspNetCore.Http.PathString("/api")).ShouldBeTrue();
      TipDiscoveryAlias.IsAliasPath(new Microsoft.AspNetCore.Http.PathString("/api/")).ShouldBeTrue();
      TipDiscoveryAlias.IsAliasPath(new Microsoft.AspNetCore.Http.PathString("/API")).ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task Rejects_Subpaths_And_Tip_Canonical()
    {
      TipDiscoveryAlias.IsAliasPath(new Microsoft.AspNetCore.Http.PathString("/api/tip")).ShouldBeFalse();
      TipDiscoveryAlias.IsAliasPath(new Microsoft.AspNetCore.Http.PathString("/api/health")).ShouldBeFalse();
      TipDiscoveryAlias.IsAliasPath(new Microsoft.AspNetCore.Http.PathString("/api/identity/agent/me")).ShouldBeFalse();
      TipDiscoveryAlias.IsAliasPath(new Microsoft.AspNetCore.Http.PathString("/llms.txt")).ShouldBeFalse();
      TipDiscoveryAlias.IsAliasPath(new Microsoft.AspNetCore.Http.PathString("/")).ShouldBeFalse();
      return Task.CompletedTask;
    }
  }

  [TestTag("Unit")]
  internal class TipEnvironment_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<TipEnvironment_Given_>();

    public static Task Enabled_Only_When_Env_Is_String_True()
    {
      var tipOptions = new TipOptions { Enabled = false };
      TipEnvironment.ApplyFromEnvironment(tipOptions, name => name == TipEnvironment.Enabled ? "true" : null);
      tipOptions.Enabled.ShouldBeTrue();

      tipOptions = new TipOptions { Enabled = true };
      TipEnvironment.ApplyFromEnvironment(tipOptions, name => name == TipEnvironment.Enabled ? "1" : null);
      tipOptions.Enabled.ShouldBeFalse();

      tipOptions = new TipOptions { Enabled = true };
      TipEnvironment.ApplyFromEnvironment(tipOptions, name => name == TipEnvironment.Enabled ? "false" : null);
      tipOptions.Enabled.ShouldBeFalse();

      return Task.CompletedTask;
    }

    public static Task PayTo_Network_Price_From_Env()
    {
      var tipOptions = new TipOptions();
      TipEnvironment.ApplyFromEnvironment(
        tipOptions,
        name => name switch
        {
          TipEnvironment.PayTo => "0x000000000000000000000000000000000000dEaD",
          TipEnvironment.Network => "eip155:84532",
          TipEnvironment.Price => "$0.25",
          _ => null,
        });

      tipOptions.PayTo.ShouldBe("0x000000000000000000000000000000000000dEaD");
      tipOptions.Network.ShouldBe("eip155:84532");
      tipOptions.Price.ShouldBe("$0.25");
      return Task.CompletedTask;
    }

    public static Task Mainnet_Sets_RequiresFacilitatorAuth_And_Cdp_Auth()
    {
      var tipOptions = new TipOptions { Network = "eip155:84532" };
      TipEnvironment.ApplyFromEnvironment(
        tipOptions,
        name => name switch
        {
          TipEnvironment.Network => "eip155:8453",
          TipEnvironment.CdpApiKeyId => "key-id",
          TipEnvironment.CdpApiKeySecret => "key-secret",
          _ => null,
        });

      tipOptions.Network.ShouldBe("eip155:8453");
      tipOptions.RequiresFacilitatorAuth.ShouldBeTrue();
      tipOptions.HasFacilitatorAuth.ShouldBeTrue();
      tipOptions.FacilitatorBase.ShouldBe(FacilitatorUrls.CdpPlatform);
      return Task.CompletedTask;
    }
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
