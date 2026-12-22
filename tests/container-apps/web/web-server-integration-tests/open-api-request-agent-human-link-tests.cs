#region Purpose
// POST /api/agent-links publishes humanPrincipalId as a required, described uuid with an example.
#endregion

#region Design
// The handler links the calling agent to the human the body names. There is no self-link
// default, so omitting the id must read as required in the document, not as an optional field.
// The host is the OpenAPI pipeline only: FastEndpoints discovers the one generated endpoint, and
// CommonServerModule.AddOpenApi runs the document transformers. No mediator graph. The contract
// validators are registered as web-server registers them, because required comes from the
// Validator's NotEmpty (OpenApiValidatorRequired), not from an attribute on the property.
// The contract's [Example] is written as an examples array (OpenApiExample, foundation-server).
// The property is a PrincipalId, so it is a $ref to the PrincipalId component, which carries type
// string and format uuid (OpenApiTypedId). The description and examples sit beside the $ref.
#endregion

namespace OpenApiRequestAgentHumanLink_;

[TestTag("OpenApi")]
internal class RequestAgentHumanLink_Given_
{
  private const string EndpointName = "RequestAgentHumanLinkEndpoint";

  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<RequestAgentHumanLink_Given_>();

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
      endpointDiscoveryOptions.Assemblies = [typeof(Program).Assembly];
      endpointDiscoveryOptions.Filter = type => string.Equals(type.Name, EndpointName, StringComparison.Ordinal);
    });
    webApplicationBuilder.Services.AddValidatorsFromAssemblyContaining<RequestAgentHumanLink.Validator>();
    CommonServerModule.AddOpenApi(webApplicationBuilder.Services, "v1", "Test API");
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

  public static async Task HumanPrincipalId_Should_Be_Required()
  {
    JsonElement schema = await RequestSchemaAsync();
    schema.TryGetProperty("required", out JsonElement required).ShouldBeTrue();
    required.EnumerateArray().Select(static item => item.GetString()).ShouldContain("humanPrincipalId");
  }

  public static async Task HumanPrincipalId_Should_Be_A_Described_Uuid_With_An_Example()
  {
    JsonElement schema = await RequestSchemaAsync();
    JsonElement property = schema.GetProperty("properties").GetProperty("humanPrincipalId");
    JsonElement component = await ComponentAsync(property.GetProperty("$ref").GetString()!);

    component.GetProperty("type").GetString().ShouldBe("string");
    component.GetProperty("format").GetString().ShouldBe("uuid");
    string description = property.GetProperty("description").GetString() ?? string.Empty;
    description.ShouldContain("human");
    description.ShouldContain("account id");
    property.TryGetProperty("examples", out JsonElement examples).ShouldBeTrue();
    JsonElement example = examples.EnumerateArray().Single();
    Guid.TryParse(example.GetString(), out Guid exampleId).ShouldBeTrue();
    exampleId.ShouldNotBe(Guid.Empty);
  }

  private static async Task<JsonElement> ComponentAsync(string reference)
  {
    JsonElement root = await DocumentRootAsync();
    return root.GetProperty("components").GetProperty("schemas").GetProperty(reference.Split('/')[^1]);
  }

  private static async Task<JsonElement> DocumentRootAsync()
  {
    using HttpResponseMessage httpResponseMessage = await HttpClient!.GetAsync("/openapi/v1.json");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.Clone();
  }

  private static async Task<JsonElement> RequestSchemaAsync()
  {
    JsonElement root = await DocumentRootAsync();

    JsonElement operation = root
      .GetProperty("paths")
      .GetProperty("/" + RequestAgentHumanLink.Command.RouteTemplate)
      .GetProperty("post");
    JsonElement schema = operation
      .GetProperty("requestBody")
      .GetProperty("content")
      .GetProperty("application/json")
      .GetProperty("schema");

    if (schema.TryGetProperty("$ref", out JsonElement reference))
    {
      string name = reference.GetString()!.Split('/')[^1];
      schema = root.GetProperty("components").GetProperty("schemas").GetProperty(name);
    }

    return schema;
  }
}
