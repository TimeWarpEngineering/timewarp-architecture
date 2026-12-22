#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211
#:property DefineConstants=$(DefineConstants);api

#region Purpose
// Jaribu runfile proving co-located real-host Hello endpoint integration (happy path + validation)
// and HostGraphFactory C-create Web(+Api) consumption (task 145-004).
#endregion

#region Design
// Host lifetime: HostGraphFactory.CreateWebWithApiAsync when api is present, else CreateWebAsync
// (C-create — fresh graph per class, no process statics). Hello is a Web-only endpoint (this
// file's #:project preamble names only web-contracts/timewarp-testing, no api-contracts) and
// never touches Graph.Api, so it degrades cleanly to a Web-only host under `--api false` (task
// 145-004 R2-1: this file feeds the web JARIBU_MULTI aggregator, which ships regardless of the
// api flag, so it MUST compile+run web-only). SetupOnce stores HostGraph; CleanUpOnce disposes
// reverse-order. Hello is [EndpointAllowAnonymous], so no auth ceremony is required.
// Task 458-004: the validation 400 is read as raw HTTP, because the typed client accepts any
// JSON media type. It must be application/problem+json with an errors map, and the published
// document must give GET /api/hello a 400 that references the one SharedProblemDetails
// component, which declares errors. No MVC ProblemDetails component remains in the document.
// Co-located Jaribu integration test. Real Web host via HostGraphFactory CreateWebWithApiAsync (api
// present) / CreateWebAsync (api absent) (C-create). Ported from
// tests/.../hello/hello-endpoint-tests.cs. DefineConstants=api: standalone `dotnet run` needs `api`
// defined so the api-flag-guarded branch below matches this monorepo's real topology (all flags
// on); generated apps never see this property — dotnet-new strips the losing branch's TEXT at
// generation time, independent of DefineConstants (see host-graph-factory.cs Design region).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Hellos
{

  using System;
  using System.Linq;
  using System.Net;
  using System.Net.Http;
  using System.Text.Json;
  using System.Threading;
  using System.Threading.Tasks;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Hellos.Hello;

  [TestTag("Integration")]
  internal class HelloEndpoint_Given_
  {
    private const string ProblemJson = "application/problem+json";
    private const string ProblemComponent = "TimeWarpFoundationTypesSharedProblemDetails";

    private static HostGraph? HostGraph;
    private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<HelloEndpoint_Given_>();

    public static async Task SetupOnce()
    {
#if(api)
      HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
      HostGraph = await HostGraphFactory.CreateWebAsync();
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

    public static async Task Ok_Given_Valid_Request()
    {
      Query query = new() { Name = "Bob" };

      OneOf<Response, FileResponse, SharedProblemDetails> response =
        await WebTestServerApplication.GetResponse<Response>(query, CancellationToken.None);

      response.Switch
      (
        response =>
        {
          response.ShouldNotBeNull();
          response.Message.ShouldBe("Hello, Bob!");
        },
        _ => throw new InvalidOperationException("Expected a Response but received a FileResponse."),
        sharedProblemDetails => throw new InvalidOperationException(
          $"Expected a Response but received SharedProblemDetails: Status={sharedProblemDetails.Status}, Title={sharedProblemDetails.Title}, Detail={sharedProblemDetails.Detail}")
      );
    }

    public static async Task ValidationError_Given_Empty_Name()
    {
      Query query = new() { Name = "" };

      await WebTestServerApplication.ConfirmEndpointValidationError<Response>(query, nameof(Query.Name));
    }

    public static async Task ProblemJson_Given_Missing_Name()
    {
      using HttpResponseMessage httpResponseMessage = await WebTestServerApplication.HttpClient.GetAsync(Query.RouteTemplate);

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
      httpResponseMessage.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
      using var bodyJsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
      bodyJsonDocument.RootElement.GetProperty("status").GetInt32().ShouldBe(400);
      bodyJsonDocument.RootElement.GetProperty("errors").ValueKind.ShouldBe(JsonValueKind.Object);
    }

    public static async Task Published_Document_Should_List_Errors_On_The_Validation_Problem()
    {
      using HttpResponseMessage httpResponseMessage = await WebTestServerApplication.HttpClient.GetAsync("/openapi/v1.json");
      string json = await httpResponseMessage.Content.ReadAsStringAsync();
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, json[..Math.Min(json.Length, 2000)]);
      using var jsonDocument = JsonDocument.Parse(json);
      JsonElement schemas = jsonDocument.RootElement.GetProperty("components").GetProperty("schemas");

      schemas.GetProperty(ProblemComponent).GetProperty("properties").TryGetProperty("errors", out _).ShouldBeTrue();
      schemas.EnumerateObject()
        .Select(static schemaJsonProperty => schemaJsonProperty.Name)
        .Where(static name => name.EndsWith("ProblemDetails", StringComparison.Ordinal))
        .ToList()
        .ShouldBe([ProblemComponent]);

      JsonElement badRequest = jsonDocument.RootElement.GetProperty("paths").EnumerateObject()
        .Single(static pathJsonProperty => string.Equals(pathJsonProperty.Name, "/" + Query.RouteTemplate, StringComparison.OrdinalIgnoreCase))
        .Value.GetProperty("get").GetProperty("responses").GetProperty("400");
      badRequest.GetProperty("content").GetProperty(ProblemJson).GetProperty("schema").GetProperty("$ref").GetString()
        .ShouldBe("#/components/schemas/" + ProblemComponent);
    }
  }

}
