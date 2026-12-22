#!/usr/bin/env -S dotnet --
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211
#:property DefineConstants=$(DefineConstants);api

#region Purpose
// Real-host proof: tight per-IP windows yield structured 429 on register + payment challenge paths.
#endregion

#region Design
// HostGraphFactory C-create with PostConfigure AbuseRateLimitOptions (Enabled=true, PermitLimit=2)
// so the suite proves rejection without waiting a production minute. WebTestServerApplication
// disables AbuseRateLimitOptions by default (task 151: agent-key / credential integration classes
// mint more principal-registration ceremonies per HostGraph than the production-ish 10/min window).
// This suite must re-enable and tighten via configureWeb — PostConfigure order after the test-host
// callback so Enabled=true wins. Structured body is application/problem+json matching
// SharedProblemDetails (status/title/detail/policy extension). Edge rate limits are out of scope.
// Isolated HttpClient per flood call sequence.
// EntraTenantLookup_Should_Return_Structured_429_After_Limit: Anonymous, so the handler never runs
// and Microsoft is not called. The limiter still counts.
// UnrelatedRoute_Should_Not_Be_Rate_Limited_By_Abuse_Policies: Health is not on either policy;
// flood must not 429 from principal/payment limiters.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Abuse
{

  using System.Net;
  using System.Net.Http.Json;
  using System.Text.Json;
  using Microsoft.Extensions.DependencyInjection;
  using Shouldly;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Integration")]
  internal class AbuseRateLimitingHttp_Given_
  {
    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<AbuseRateLimitingHttp_Given_>();

    public static async Task SetupOnce()
    {
#if(api)
      HostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureWeb: TightenLimits);
#else
      HostGraph = await HostGraphFactory.CreateWebAsync(configureWeb: TightenLimits);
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

    public static async Task PrincipalRegistration_Should_Return_Structured_429_After_Limit()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      const string path = "/api/identity/agent/register/options";

      HttpStatusCode firstHttpStatusCode = (await httpClient.PostAsync(path, content: null)).StatusCode;
      HttpStatusCode secondHttpStatusCode = (await httpClient.PostAsync(path, content: null)).StatusCode;
      using HttpResponseMessage thirdHttpResponseMessage = await httpClient.PostAsync(path, content: null);

      firstHttpStatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
      secondHttpStatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
      thirdHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);

      await AssertStructured429(thirdHttpResponseMessage, AbuseRateLimitingModule.PrincipalRegistrationPolicy);
    }

    public static async Task PaymentChallenge_Should_Return_Structured_429_After_Limit()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      const string path = "/api/tip";

      HttpStatusCode firstHttpStatusCode = (await httpClient.GetAsync(path)).StatusCode;
      HttpStatusCode secondHttpStatusCode = (await httpClient.GetAsync(path)).StatusCode;
      using HttpResponseMessage thirdHttpResponseMessage = await httpClient.GetAsync(path);

      firstHttpStatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
      secondHttpStatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
      thirdHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);

      await AssertStructured429(thirdHttpResponseMessage, AbuseRateLimitingModule.PaymentChallengePolicy);
    }

    public static async Task EntraTenantLookup_Should_Return_Structured_429_After_Limit()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      const string path = "/api/settings/entra-tenant?domain=contoso.com";

      HttpStatusCode firstHttpStatusCode = (await httpClient.GetAsync(path)).StatusCode;
      HttpStatusCode secondHttpStatusCode = (await httpClient.GetAsync(path)).StatusCode;
      using HttpResponseMessage thirdHttpResponseMessage = await httpClient.GetAsync(path);

      firstHttpStatusCode.ShouldBe(HttpStatusCode.Unauthorized);
      secondHttpStatusCode.ShouldBe(HttpStatusCode.Unauthorized);
      thirdHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);

      await AssertStructured429(thirdHttpResponseMessage, AbuseRateLimitingModule.EntraTenantLookupPolicy);
    }

    public static async Task UnrelatedRoute_Should_Not_Be_Rate_Limited_By_Abuse_Policies()
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      for (int i = 0; i < 8; i++)
      {
        using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/api/health");
        httpResponseMessage.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
      }
    }

    private static void TightenLimits(IServiceCollection serviceCollection)
    {
      serviceCollection.PostConfigure<AbuseRateLimitOptions>(abuseRateLimitOptions =>
      {
        abuseRateLimitOptions.Enabled = true;
        abuseRateLimitOptions.PrincipalRegistrationSlidingWindowLimitOptions.PermitLimit = 2;
        abuseRateLimitOptions.PrincipalRegistrationSlidingWindowLimitOptions.WindowSeconds = 60;
        abuseRateLimitOptions.PrincipalRegistrationSlidingWindowLimitOptions.SegmentsPerWindow = 6;
        abuseRateLimitOptions.PaymentChallengeSlidingWindowLimitOptions.PermitLimit = 2;
        abuseRateLimitOptions.PaymentChallengeSlidingWindowLimitOptions.WindowSeconds = 60;
        abuseRateLimitOptions.PaymentChallengeSlidingWindowLimitOptions.SegmentsPerWindow = 6;
        abuseRateLimitOptions.EntraTenantLookupSlidingWindowLimitOptions.PermitLimit = 2;
        abuseRateLimitOptions.EntraTenantLookupSlidingWindowLimitOptions.WindowSeconds = 60;
        abuseRateLimitOptions.EntraTenantLookupSlidingWindowLimitOptions.SegmentsPerWindow = 6;
      });
    }

    private static async Task AssertStructured429(HttpResponseMessage httpResponseMessage, string expectedPolicy)
    {
      httpResponseMessage.Content.Headers.ContentType.ShouldNotBeNull();
      httpResponseMessage.Content.Headers.ContentType.MediaType.ShouldBe("application/problem+json");

      SharedProblemDetails? sharedProblemDetails =
        await httpResponseMessage.Content.ReadFromJsonAsync<SharedProblemDetails>(ContractSerializationDefaults.JsonSerializerOptions);
      sharedProblemDetails.ShouldNotBeNull();
      sharedProblemDetails.Status.ShouldBe(429);
      sharedProblemDetails.Title.ShouldBe("Too Many Requests");
      sharedProblemDetails.Detail.ShouldNotBeNullOrWhiteSpace();

      sharedProblemDetails.Extensions.ShouldContainKey("policy");
      string? policy = ReadExtensionString(sharedProblemDetails.Extensions["policy"]);
      policy.ShouldBe(expectedPolicy);
    }

    private static string? ReadExtensionString(object? value) =>
      value switch
      {
        null => null,
        string s => s,
        JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
        JsonElement element => element.ToString(),
        _ => value.ToString(),
      };
  }
}
