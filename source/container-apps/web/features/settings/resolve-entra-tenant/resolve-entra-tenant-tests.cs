#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:package Microsoft.Extensions.Caching.Memory
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008
#:property UseArchitectureAttributesNamespace=true

#region Purpose
// ResolveEntraTenant JSON round-trip, domain validation, and distinct problem statuses.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Settings
{
  using System.Net;
  using System.Net.Http;
  using System.Text;
  using System.Text.Json;
  using System.Threading;
  using System.Threading.Tasks;
  using Microsoft.Extensions.Caching.Memory;
  using Microsoft.Extensions.Logging.Abstractions;
  using OneOf;
  using Shouldly;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Settings.ResolveEntraTenant;
  using LookupHandler = TimeWarp.Architecture.Features.Settings.Application.ResolveEntraTenant.Handler;

  [TestTag("Contracts")]
  internal class ResolveEntraTenant_Given_
  {
    [ExternalId("Microsoft Entra mints the tenant id.")]
    private static readonly Guid TenantId = Guid.Parse("11111111-2222-3333-4444-555555555555");

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ResolveEntraTenant_Given_>();

    public static Task Response_Should_Round_Trip_Through_Json()
    {
      Response response = new(TenantId, "contoso.com");

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(json, ContractSerializationDefaults.JsonSerializerOptions);

      json.ShouldContain("\"tenantId\"");
      json.ShouldContain("\"domain\":\"contoso.com\"");
      parsedResponse.ShouldNotBeNull();
      parsedResponse.TenantId.ShouldBe(TenantId);
      parsedResponse.Domain.ShouldBe("contoso.com");
      return Task.CompletedTask;
    }

    public static Task Query_Should_Round_Trip_The_Domain()
    {
      Query query = new() { Domain = "contoso.com" };

      string json = JsonSerializer.Serialize(query, ContractSerializationDefaults.JsonSerializerOptions);
      Query? parsedQuery = JsonSerializer.Deserialize<Query>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedQuery.ShouldNotBeNull();
      parsedQuery.Domain.ShouldBe("contoso.com");
      query.GetRouteWithQueryString().ShouldBe("api/settings/entra-tenant?Domain=contoso.com");
      return Task.CompletedTask;
    }

    public static Task Blank_Domain_Should_Fail_Validation()
    {
      FluentValidation.Results.ValidationResult validationResult = new Validator().Validate(new Query { Domain = "  " });
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.Single().ErrorMessage.ShouldBe("Enter a domain or organization ID.");
      validationResult = new Validator().Validate(new Query { Domain = "11111111-2222" });
      validationResult.Errors.Single().ErrorMessage.ShouldBe("'11111111-2222' is not a domain or an organization ID.");
      return Task.CompletedTask;
    }

    public static async Task Not_Found_Should_Be_404()
    {
      OneOf<Response, SharedProblemDetails> result = await HandleAsync(
        _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
          Content = new StringContent("{}", Encoding.UTF8, "application/json")
        });

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(404);
      result.AsT1.Title.ShouldBe("Organization not found");
    }

    public static async Task Unexpected_Issuer_Should_Be_502()
    {
      OneOf<Response, SharedProblemDetails> result = await HandleAsync(
        _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
          Content = new StringContent("""{"issuer":"https://example.com/tenant/v2.0"}""", Encoding.UTF8, "application/json")
        });

      result.IsT1.ShouldBeTrue();
      result.AsT1.Status.ShouldBe(502);
      result.AsT1.Title.ShouldBe("Organization could not be verified");
      result.AsT1.Detail.ShouldBe("Microsoft could not confirm which organization owns 'contoso.com'.");
    }

    public static async Task Found_Should_Return_The_Parsed_Tenant()
    {
      OneOf<Response, SharedProblemDetails> result = await HandleAsync(
        _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
          Content = new StringContent(
            $$"""{"issuer":"https://login.microsoftonline.com/{{TenantId:D}}/v2.0"}""",
            Encoding.UTF8,
            "application/json")
        });

      result.IsT0.ShouldBeTrue();
      result.AsT0.TenantId.ShouldBe(TenantId);
      result.AsT0.Domain.ShouldBe("contoso.com");
    }

    public static async Task Sign_In_Fills_Only_A_Domain_That_Resolves_To_The_Signed_Tenant()
    {
      foreach (bool matches in new[] { false, true })
      {
        Guid issuer = matches ? TenantId : Guid.NewGuid();
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        using var scriptedHandler = new ScriptedHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
          Content = new StringContent($$"""{"issuer":"https://login.microsoftonline.com/{{issuer:D}}/v2.0"}""")
        });
        var entraTenantResolver = new EntraTenantResolver(new ScriptedFactory(scriptedHandler), memoryCache, NullLogger<EntraTenantResolver>.Instance);
        var inMemorySiteSettingsStore = new InMemorySiteSettingsStore();
        await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(TenantId)]));
        await Identity.Application.EntraOrganization.FillDomainAsync(
          new(TenantId, Guid.NewGuid(), $"https://login.microsoftonline.com/{TenantId:D}/v2.0", null, "a@partner.example"),
          inMemorySiteSettingsStore, entraTenantResolver, CancellationToken.None);
        (await inMemorySiteSettingsStore.GetAsync()).ShouldNotBeNull().EntraAcceptedTenants.Single().Domain.ShouldBe(matches ? "partner.example" : null);
      }
    }

    public static async Task Id_Should_Use_Optional_Graph_Metadata_Or_Keep_The_Id()
    {
      foreach (bool granted in new[] { true, false })
      {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        using var scriptedHandler = new ScriptedHandler(httpRequestMessage =>
        {
          if (httpRequestMessage.Method == HttpMethod.Post)
          {
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"access_token":"test"}""") };
          }

          httpRequestMessage.RequestUri.ShouldNotBeNull().AbsoluteUri.ShouldContain("findTenantInformationByTenantId");
          return granted
            ? new HttpResponseMessage(HttpStatusCode.OK)
            {
              Content = new StringContent($$"""{"tenantId":"{{TenantId:D}}","displayName":"Acme","defaultDomainName":"acme.example"}""")
            }
            : new HttpResponseMessage(HttpStatusCode.Forbidden);
        });
        var scriptedFactory = new ScriptedFactory(scriptedHandler);
        var entraTenantResolver = new EntraTenantResolver(scriptedFactory, memoryCache, NullLogger<EntraTenantResolver>.Instance);
        Microsoft.Extensions.Options.IOptions<Identity.Application.EntraAuthenticationOptions> options = Microsoft.Extensions.Options.Options.Create(new Identity.Application.EntraAuthenticationOptions
        {
          TenantId = TenantId.ToString("D"), ClientId = "test", ClientSecret = "test"
        });
        var lookupHandler = new LookupHandler(entraTenantResolver, options, scriptedFactory);
        var query = new Query { Domain = TenantId.ToString("D") };
        new Validator().Validate(query).IsValid.ShouldBeTrue();
        OneOf<Response, SharedProblemDetails> result = await lookupHandler.Handle(query, CancellationToken.None);
        result.AsT0.TenantId.ShouldBe(TenantId);
        result.AsT0.DisplayName.ShouldBe(granted ? "Acme" : null);
        result.AsT0.Domain.ShouldBe(granted ? "acme.example" : null);
      }
    }

    private static async Task<OneOf<Response, SharedProblemDetails>> HandleAsync(
      Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
      var scriptedHandler = new ScriptedHandler(respond);
      using var memoryCache = new MemoryCache(new MemoryCacheOptions());
      var entraTenantResolver = new EntraTenantResolver(
        new ScriptedFactory(scriptedHandler),
        memoryCache,
        NullLogger<EntraTenantResolver>.Instance,
        TimeSpan.FromSeconds(2),
        TimeSpan.FromMinutes(1));
      var lookupHandler = new LookupHandler(entraTenantResolver, Microsoft.Extensions.Options.Options.Create(new Identity.Application.EntraAuthenticationOptions()), new ScriptedFactory(scriptedHandler));
      return await lookupHandler.Handle(new Query { Domain = "contoso.com" }, CancellationToken.None);
    }

    private sealed class ScriptedHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
      protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(respond(request));
    }

    private sealed class ScriptedFactory(HttpMessageHandler httpMessageHandler) : IHttpClientFactory
    {
      public HttpClient CreateClient(string name) =>
        new(httpMessageHandler, disposeHandler: false) { Timeout = Timeout.InfiniteTimeSpan };
    }
  }
}
