#region Purpose
// The OpenAPI operations for sign-out, its antiforgery token, and the Entra challenge state the wire contract.
#endregion

#region Design
// These hand-written FastEndpoints are documented, not excluded. FastEndpoints'
// default 204 is gone; each operation carries the statuses, headers, parameters, and body the
// handler uses. A tiny FastEndpoints host discovers the three real endpoint types; OpenAPI reads
// Configure() only. The form field name comes from the host's AntiforgeryOptions, so the test
// reads the same options instead of spelling the default.
#endregion

namespace OpenApiBrowserNavigation_;

[TestTag("OpenApi")]
internal class Document_Given_
{
  private static readonly HashSet<string> EndpointNames = new(StringComparer.Ordinal)
  {
    nameof(SignOutBrowserSessionEndpoint),
    nameof(SignOutAntiforgeryTokenEndpoint),
    nameof(ChallengeEntraEndpoint),
  };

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
        EnvironmentName = Environments.Production,
      }
    );
    webApplicationBuilder.WebHost.UseTestServer();
    webApplicationBuilder.Services.AddAntiforgery();
    webApplicationBuilder.Services.AddFastEndpoints(endpointDiscoveryOptions =>
    {
      endpointDiscoveryOptions.DisableAutoDiscovery = true;
      endpointDiscoveryOptions.Assemblies = [typeof(Program).Assembly];
      endpointDiscoveryOptions.Filter = type => EndpointNames.Contains(type.Name);
    });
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

  public static async Task SignOut_Should_Document_Redirect_BadRequest_And_Form_Field()
  {
    JsonElement root = await DocumentRootAsync();
    JsonElement operation = Operation(root, SignOutBrowserSession.Path, "post");
    JsonElement responses = operation.GetProperty("responses");

    responses.TryGetProperty("204", out _).ShouldBeFalse();
    responses.TryGetProperty("400", out _).ShouldBeTrue();
    AssertLocation(responses.GetProperty("303"), SignOutBrowserSession.RedirectPath);

    string fieldName = WebApplication!.Services.GetRequiredService<IOptions<AntiforgeryOptions>>().Value.FormFieldName;
    JsonElement body = operation.GetProperty("requestBody");
    body.GetProperty("required").GetBoolean().ShouldBeTrue();
    JsonElement content = body.GetProperty("content");
    content.EnumerateObject().Select(static jsonProperty => jsonProperty.Name).ShouldBe(["application/x-www-form-urlencoded"]);
    JsonElement schema = content.GetProperty("application/x-www-form-urlencoded").GetProperty("schema");
    schema.GetProperty("properties").TryGetProperty(fieldName, out _).ShouldBeTrue();
    schema.GetProperty("required").EnumerateArray().Select(static item => item.GetString()).ShouldContain(fieldName);
  }

  public static async Task AntiforgeryToken_Should_Document_The_Json_Token_Body()
  {
    JsonElement root = await DocumentRootAsync();
    JsonElement responses = Operation(root, SignOutBrowserSession.AntiforgeryTokenPath, "get").GetProperty("responses");

    responses.TryGetProperty("204", out _).ShouldBeFalse();
    JsonElement schema = responses.GetProperty("200").GetProperty("content")
      .GetProperty("application/json").GetProperty("schema");
    JsonElement properties = Resolve(root, schema).GetProperty("properties");
    properties.TryGetProperty("formFieldName", out _).ShouldBeTrue();
    properties.TryGetProperty("requestToken", out _).ShouldBeTrue();
  }

  public static async Task EntraChallenge_Should_Document_Mode_And_Redirect()
  {
    JsonElement root = await DocumentRootAsync();
    JsonElement operation = Operation(root, ChallengeEntra.Path, "get");
    JsonElement responses = operation.GetProperty("responses");

    responses.TryGetProperty("204", out _).ShouldBeFalse();
    AssertLocation(responses.GetProperty("302"), expectedExample: null);

    JsonElement mode = Parameter(operation, "mode");
    mode.GetProperty("in").GetString().ShouldBe("query");
    mode.GetProperty("required").GetBoolean().ShouldBeTrue();
    mode.GetProperty("schema").GetProperty("enum").EnumerateArray().Select(static item => item.GetString())
      .ShouldBe([EntraTicketProcessor.ModeLink, EntraTicketProcessor.ModeBootstrap]);

    JsonElement returnUrl = Parameter(operation, "returnUrl");
    returnUrl.GetProperty("in").GetString().ShouldBe("query");
    bool required = returnUrl.TryGetProperty("required", out JsonElement value) && value.GetBoolean();
    required.ShouldBeFalse();
  }

  private static void AssertLocation(JsonElement response, string? expectedExample)
  {
    JsonElement location = response.GetProperty("headers").GetProperty("Location");
    location.GetProperty("schema").GetProperty("type").GetString().ShouldBe("string");
    if (expectedExample is not null)
    {
      location.GetProperty("example").GetString().ShouldBe(expectedExample);
    }
  }

  private static JsonElement Parameter(JsonElement operation, string name)
  {
    return operation.GetProperty("parameters").EnumerateArray()
      .Single(parameter => parameter.GetProperty("name").GetString() == name);
  }

  private static JsonElement Resolve(JsonElement root, JsonElement schema)
  {
    if (!schema.TryGetProperty("$ref", out JsonElement reference))
    {
      return schema;
    }

    string id = reference.GetString()!["#/components/schemas/".Length..];
    return root.GetProperty("components").GetProperty("schemas").GetProperty(id);
  }

  private static JsonElement Operation(JsonElement root, string path, string method)
  {
    return root.GetProperty("paths").GetProperty(path).GetProperty(method);
  }

  private static async Task<JsonElement> DocumentRootAsync()
  {
    using HttpResponseMessage httpResponseMessage = await HttpClient!.GetAsync("/openapi/v1.json");
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, json);
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.Clone();
  }
}
