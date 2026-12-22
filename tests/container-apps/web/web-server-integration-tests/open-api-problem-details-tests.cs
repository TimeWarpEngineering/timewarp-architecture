#region Purpose
// The OpenAPI document has one problem details schema, and every problem+json response references it.
#endregion

#region Design
// The host is the OpenAPI pipeline only: FastEndpoints discovers the web-server
// endpoints plus the probes in this file, with the agent bearer and session cookie registrations
// web-server passes, so bearer 401 and 403 are in the scan. No mediator graph.
// The SharedProblemDetails component must declare errors (map of string arrays) and allow
// extension members. Every problem+json response, on every operation, must be a $ref to it.
// A probe declares ProducesProblem, which registers MVC ProblemDetails; once the OneOf
// transformer rewrites that response, no other *ProblemDetails component may remain.
// A request type with a registered IValidator documents 400, as FluentValidationBehavior returns
// it; the host registers one probe validator, as web-server's AddValidatorsFromAssemblyContaining
// does for contract validators. A request type without one has no 400.
#endregion

namespace OpenApiProblemDetails_;

[TestTag("OpenApi")]
internal class Document_Given_
{
  private const string ProblemJson = "application/problem+json";
  private const string ProblemComponent = "TimeWarpFoundationTypesSharedProblemDetails";
  private const string ProblemSchema = "#/components/schemas/" + ProblemComponent;

  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Document_Given_>();

  public static async Task SetupOnce()
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder
    (
      new WebApplicationOptions
      {
        EnvironmentName = Environments.Development,
      }
    );
    webApplicationBuilder.WebHost.UseTestServer();
    webApplicationBuilder.Services.AddFastEndpoints(endpointDiscoveryOptions =>
    {
      endpointDiscoveryOptions.DisableAutoDiscovery = true;
      endpointDiscoveryOptions.Assemblies = [typeof(Program).Assembly, typeof(ProblemProbeValidatedEndpoint).Assembly];
      endpointDiscoveryOptions.Filter = type => type.Assembly == typeof(Program).Assembly
        || type.Namespace == typeof(ProblemProbeValidatedEndpoint).Namespace;
    });
    webApplicationBuilder.Services.AddScoped<IValidator<ProblemProbeRequest>, ProblemProbeRequestValidator>();
    CommonServerModule.AddOpenApi
    (
      webApplicationBuilder.Services,
      "v1",
      "Test API",
      OpenApiAgentBearerRegistration.Create(),
      openApiSessionCookie: OpenApiSessionCookieRegistration.Create()
    );
    WebApplication = webApplicationBuilder.Build();
    WebApplication.UseFastEndpoints(config =>
    {
      config.Endpoints.RoutePrefix = null;
      config.Endpoints.AllowEmptyRequestDtos = true;
    });
    CommonServerModule.UseScalarApiReference(WebApplication, "v1", "Test API");
    await WebApplication.StartAsync();
    HttpClient = WebApplication.GetTestClient();
  }

  public static async Task CleanUpOnce()
  {
    HttpClient?.Dispose();
    HttpClient = null;
    if (WebApplication is not null)
    {
      await WebApplication.DisposeAsync();
      WebApplication = null;
    }
  }

  public static async Task Shared_Component_Should_Declare_Errors_And_Allow_Extensions()
  {
    JsonElement problem = (await DocumentRootAsync()).GetProperty("components").GetProperty("schemas")
      .GetProperty(ProblemComponent);

    JsonElement properties = problem.GetProperty("properties");
    foreach (string member in new[] { "type", "title", "status", "detail", "instance", "errors" })
    {
      properties.TryGetProperty(member, out _).ShouldBeTrue(member);
    }

    JsonElement errors = properties.GetProperty("errors");
    errors.GetProperty("type").GetString().ShouldBe("object");
    JsonElement messages = errors.GetProperty("additionalProperties");
    messages.GetProperty("type").GetString().ShouldBe("array");
    messages.GetProperty("items").GetProperty("type").GetString().ShouldBe("string");
    problem.GetProperty("additionalProperties").ValueKind
      .ShouldBe(JsonValueKind.Object, "Extension members such as traceId must be allowed.");
  }

  public static async Task No_Other_Problem_Details_Component_Should_Remain()
  {
    List<string> names = (await DocumentRootAsync()).GetProperty("components").GetProperty("schemas")
      .EnumerateObject()
      .Select(static schemaJsonProperty => schemaJsonProperty.Name)
      .Where(static name => name.EndsWith("ProblemDetails", StringComparison.Ordinal))
      .ToList();

    names.ShouldBe([ProblemComponent]);
  }

  public static async Task Every_Problem_Json_Response_Should_Reference_The_Component()
  {
    JsonElement document = await DocumentRootAsync();
    HashSet<string> statuses = new(StringComparer.Ordinal);
    List<string> wrong = [];
    foreach (JsonProperty pathJsonProperty in document.GetProperty("paths").EnumerateObject())
    {
      foreach (JsonProperty operationJsonProperty in pathJsonProperty.Value.EnumerateObject())
      {
        if (!operationJsonProperty.Value.TryGetProperty("responses", out JsonElement responses))
        {
          continue;
        }

        foreach (JsonProperty responseJsonProperty in responses.EnumerateObject())
        {
          if (!responseJsonProperty.Value.TryGetProperty("content", out JsonElement content)
            || !content.TryGetProperty(ProblemJson, out JsonElement mediaType))
          {
            continue;
          }

          statuses.Add(responseJsonProperty.Name);
          if (!mediaType.GetProperty("schema").TryGetProperty("$ref", out JsonElement reference)
            || reference.GetString() != ProblemSchema)
          {
            wrong.Add($"{operationJsonProperty.Name} {pathJsonProperty.Name} {responseJsonProperty.Name}");
          }
        }
      }
    }

    wrong.ShouldBeEmpty($"problem+json responses without $ref {ProblemSchema}: {string.Join(", ", wrong)}");
    foreach (string status in new[] { "default", "400", "401", "403", "422" })
    {
      statuses.ShouldContain(status, $"No problem+json {status} response was scanned.");
    }
  }

  public static async Task Validated_Request_Should_Publish_400_Problem()
  {
    JsonElement badRequest = (await ResponsesAsync(ProblemProbeValidatedEndpoint.Route, "post")).GetProperty("400");

    badRequest.GetProperty("content").GetProperty(ProblemJson).GetProperty("schema").GetProperty("$ref").GetString()
      .ShouldBe(ProblemSchema);
    badRequest.GetProperty("description").GetString()!.ShouldContain("errors");
  }

  public static async Task Request_Without_Validator_Should_Not_Publish_400()
  {
    JsonElement responses = await ResponsesAsync(ProblemProbeExplicitStatusEndpoint.Route, "get");

    responses.TryGetProperty("400", out _).ShouldBeFalse();
  }

  private static async Task<JsonElement> ResponsesAsync(string path, string method)
  {
    JsonElement paths = (await DocumentRootAsync()).GetProperty("paths");
    return paths.GetProperty(path).GetProperty(method).GetProperty("responses").Clone();
  }

  private static async Task<JsonElement> DocumentRootAsync()
  {
    using HttpResponseMessage httpResponseMessage = await HttpClient!.GetAsync("/openapi/v1.json");
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, json[..Math.Min(json.Length, 2000)]);
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.Clone();
  }
}

internal sealed class ProblemProbeRequest
{
  public string Name { get; set; } = null!;
}

internal sealed class ProblemProbeResponse
{
  public string Message { get; set; } = string.Empty;
}

internal sealed class ProblemProbeRequestValidator : AbstractValidator<ProblemProbeRequest>
{
  public ProblemProbeRequestValidator()
  {
    RuleFor(static problemProbeRequest => problemProbeRequest.Name).NotEmpty();
  }
}

internal sealed class ProblemProbeValidatedEndpoint : Endpoint<ProblemProbeRequest, OneOf<ProblemProbeResponse, SharedProblemDetails>>
{
  internal const string Route = "/probe/problem-validated";

  public override void Configure()
  {
    Post(Route);
    AllowAnonymous();
  }

  public override Task HandleAsync(ProblemProbeRequest req, CancellationToken ct)
  {
    _ = req;
    _ = ct;
    return Task.CompletedTask;
  }
}

internal sealed class ProblemProbeExplicitStatusEndpoint : EndpointWithoutRequest<OneOf<ProblemProbeResponse, SharedProblemDetails>>
{
  internal const string Route = "/probe/problem-explicit-status";

  public override void Configure()
  {
    Get(Route);
    AllowAnonymous();
    Description(static routeHandlerBuilder => routeHandlerBuilder.ProducesProblem(StatusCodes.Status422UnprocessableEntity));
  }

  public override Task HandleAsync(CancellationToken ct)
  {
    _ = ct;
    return Task.CompletedTask;
  }
}
