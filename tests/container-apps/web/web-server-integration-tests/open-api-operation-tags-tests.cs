#region Purpose
// Every web-server OpenAPI operation carries a tag, so Scalar and client codegen can group it.
#endregion

#region Design
// The generator emits Description.WithTags from the namespace leaf, but hand-written
// endpoints set their own tag, and five shipped without one. Scanning the whole document catches
// the next hand-written endpoint that forgets. A tiny FastEndpoints host discovers every endpoint
// type in the web-server assembly. It does not boot the mediator graph; OpenAPI reads Configure() only.
#endregion

namespace OpenApiOperationTags_;

[TestTag("OpenApi")]
internal class Document_Given_
{
  private static readonly string[] Methods = ["get", "put", "post", "delete", "patch", "head", "options", "trace"];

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
      endpointDiscoveryOptions.Assemblies = [typeof(Program).Assembly];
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

  public static async Task Every_Operation_Should_Have_A_Tag()
  {
    JsonElement document = await DocumentRootAsync();
    List<string> untagged = [];
    int operationCount = 0;
    foreach (JsonProperty pathJsonProperty in document.GetProperty("paths").EnumerateObject())
    {
      foreach (string method in Methods)
      {
        if (!pathJsonProperty.Value.TryGetProperty(method, out JsonElement operation))
        {
          continue;
        }

        operationCount++;
        if (Tags(operation).Count == 0)
        {
          untagged.Add($"{method.ToUpperInvariant()} {pathJsonProperty.Name}");
        }
      }
    }

    operationCount.ShouldBeGreaterThan(0);
    untagged.ShouldBeEmpty($"Operations without OpenAPI tags: {string.Join(", ", untagged)}");
  }

  public static async Task Hand_Written_Endpoints_Should_Use_Their_Feature_Tag()
  {
    JsonElement document = await DocumentRootAsync();
#if postgres
    Tags(Operation(document, "/api/feedback/attachments", "post")).ShouldBe(["Feedback"]);
    Tags(Operation(document, "/api/feedback/attachments/{feedbackAttachmentId}", "get")).ShouldBe(["Feedback"]);
#endif
    Tags(Operation(document, "/api/identity/entra/challenge", "get")).ShouldBe(["Identity"]);
    Tags(Operation(document, "/identity/sign-out", "post")).ShouldBe(["Identity"]);
    Tags(Operation(document, "/identity/sign-out/antiforgery-token", "get")).ShouldBe(["Identity"]);
  }

  private static List<string> Tags(JsonElement operation)
  {
    if (!operation.TryGetProperty("tags", out JsonElement tags))
    {
      return [];
    }

    return tags.EnumerateArray()
      .Select(static tag => tag.GetString() ?? string.Empty)
      .Where(static tag => tag.Length > 0)
      .ToList();
  }

  private static JsonElement Operation(JsonElement document, string path, string method)
  {
    JsonElement paths = document.GetProperty("paths");
    foreach (JsonProperty itemJsonProperty in paths.EnumerateObject())
    {
      if (string.Equals(itemJsonProperty.Name, path, StringComparison.OrdinalIgnoreCase)
        && itemJsonProperty.Value.TryGetProperty(method, out JsonElement operation))
      {
        return operation;
      }
    }

    string known = string.Join(", ", paths.EnumerateObject().Select(static jsonProperty => jsonProperty.Name));
    throw new InvalidOperationException($"Missing {method} {path}. Paths: {known}");
  }

  private static async Task<JsonElement> DocumentRootAsync()
  {
    using HttpResponseMessage httpResponseMessage = await HttpClient!.GetAsync("/openapi/v1.json");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.Clone();
  }
}
