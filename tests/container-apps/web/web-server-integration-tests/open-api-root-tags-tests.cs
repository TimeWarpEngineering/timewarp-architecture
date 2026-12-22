#region Purpose
// The web-server OpenAPI document declares and describes every operation tag at the root, and publishes contact and license from repository metadata.
#endregion

#region Design
// The first host registers every web-server endpoint type, the public web routes,
// and WebServerOpenApiTags.DocumentInfo(), as program.cs does, over the OpenAPI pipeline only (no
// mediator graph). Root tags must equal the tags operations use, each with a description, and
// every description in WebServerOpenApiTags must name a tag in use, so the map cannot go stale
// when a slice is removed. Contact and license are compared with the AssemblyMetadata
// msbuild/open-api-document-metadata.props writes, read here on their own. The second host gives
// the hello endpoint an empty description map, and the document check must fail the request
// naming the tag.
#endregion

namespace OpenApiRootTags_;

[TestTag("OpenApi")]
internal class Document_Given_
{
  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Document_Given_>();

  public static async Task SetupOnce()
  {
    (WebApplication, HttpClient) = await RootTagsHost.StartAsync
    (
      endpointName: null,
      documentPublicWebRoutes: true,
      WebServerOpenApiTags.DocumentInfo()
    );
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

  public static async Task Root_Tags_Should_Equal_The_Operation_Tags()
  {
    JsonElement document = await RootTagsHost.DocumentRootAsync(HttpClient!);

    SortedSet<string> operationTagsSortedSet = RootTagsHost.OperationTags(document);
    SortedSet<string> rootTagsSortedSet = new(RootTagsHost.RootTags(document).Keys, StringComparer.Ordinal);

    operationTagsSortedSet.Count.ShouldBeGreaterThan(0);
    rootTagsSortedSet.ShouldBe(operationTagsSortedSet, $"Root tags: {string.Join(", ", rootTagsSortedSet)}. Operation tags: {string.Join(", ", operationTagsSortedSet)}");
  }

  public static async Task Every_Root_Tag_Should_Have_A_Description()
  {
    JsonElement document = await RootTagsHost.DocumentRootAsync(HttpClient!);

    var undescribed = RootTagsHost.RootTags(document)
      .Where(static tagKeyValuePair => string.IsNullOrWhiteSpace(tagKeyValuePair.Value))
      .Select(static tagKeyValuePair => tagKeyValuePair.Key)
      .ToList();

    undescribed.ShouldBeEmpty($"Root tags without a description: {string.Join(", ", undescribed)}");
  }

  public static async Task Every_Description_Should_Name_A_Tag_In_Use()
  {
    JsonElement document = await RootTagsHost.DocumentRootAsync(HttpClient!);
    SortedSet<string> operationTagsSortedSet = RootTagsHost.OperationTags(document);

    var unused = WebServerOpenApiTags.Descriptions.Keys
      .Where(name => !operationTagsSortedSet.Contains(name))
      .ToList();

    unused.ShouldBeEmpty($"WebServerOpenApiTags descriptions no operation uses: {string.Join(", ", unused)}");
  }

  public static async Task Info_Should_Publish_Contact_And_License_From_Repository_Metadata()
  {
    JsonElement document = await RootTagsHost.DocumentRootAsync(HttpClient!);
    JsonElement info = document.GetProperty("info");
    Assembly webServerAssembly = typeof(WebServerOpenApiTags).Assembly;
    string contactUrl = Metadata(webServerAssembly, OpenApiDocumentInfo.ContactUrlMetadataKey);
    string license = Metadata(webServerAssembly, OpenApiDocumentInfo.LicenseMetadataKey);

    Uri.TryCreate(contactUrl, UriKind.Absolute, out Uri? contactUri).ShouldBeTrue();
    contactUri!.Scheme.ShouldBe(Uri.UriSchemeHttps);
    new Uri(info.GetProperty("contact").GetProperty("url").GetString()!).ShouldBe(contactUri);
    info.GetProperty("license").GetProperty("name").GetString().ShouldBe(license);
    info.GetProperty("license").GetProperty("identifier").GetString().ShouldBe(license);
  }

  private static string Metadata(Assembly assembly, string key) =>
    assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
      .Single(assemblyMetadataAttribute => assemblyMetadataAttribute.Key == key)
      .Value
      .ShouldNotBeNull();
}

[TestTag("OpenApi")]
internal class UndescribedTag_Given_
{
  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<UndescribedTag_Given_>();

  public static async Task SetupOnce()
  {
    (WebApplication, HttpClient) = await RootTagsHost.StartAsync
    (
      nameof(HelloEndpoint),
      documentPublicWebRoutes: false,
      new OpenApiDocumentInfo(new Uri("https://example.test/repository"), "MIT", new Dictionary<string, string>())
    );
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

  public static async Task Document_Check_Should_Fail_Naming_The_Tag()
  {
    using HttpResponseMessage httpResponseMessage = await HttpClient!.GetAsync(RootTagsHost.DocumentPath);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    body.ShouldContain("OpenApiRootTags");
    body.ShouldContain("Hellos");
  }
}

internal static class RootTagsHost
{
  internal const string DocumentPath = "/openapi/v1.json";

  private static readonly string[] Methods = ["get", "put", "post", "delete", "patch", "head", "options", "trace"];

  internal static async Task<(WebApplication App, HttpClient Client)> StartAsync
  (
    string? endpointName,
    bool documentPublicWebRoutes,
    OpenApiDocumentInfo openApiDocumentInfo
  )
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
      if (endpointName is not null)
      {
        endpointDiscoveryOptions.Filter = type => string.Equals(type.Name, endpointName, StringComparison.Ordinal);
      }
    });
    CommonServerModule.AddOpenApi
    (
      webApplicationBuilder.Services,
      "v1",
      "Test API",
      openApiAgentBearer: null,
      documentPublicWebRoutes: documentPublicWebRoutes,
      openApiDocumentInfo: openApiDocumentInfo
    );
    WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.UseFastEndpoints(config =>
    {
      config.Endpoints.RoutePrefix = null;
      config.Endpoints.AllowEmptyRequestDtos = true;
    });
    CommonServerModule.UseScalarApiReference(webApplication, "v1", "Test API");
    await webApplication.StartAsync();
    return (webApplication, webApplication.GetTestClient());
  }

  internal static async Task<JsonElement> DocumentRootAsync(HttpClient httpClient)
  {
    using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(DocumentPath);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, json);
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.Clone();
  }

  internal static SortedSet<string> OperationTags(JsonElement document)
  {
    SortedSet<string> tagsSortedSet = new(StringComparer.Ordinal);
    foreach (JsonProperty pathJsonProperty in document.GetProperty("paths").EnumerateObject())
    {
      foreach (string method in Methods)
      {
        if (pathJsonProperty.Value.TryGetProperty(method, out JsonElement operation)
          && operation.TryGetProperty("tags", out JsonElement operationTags))
        {
          foreach (JsonElement tag in operationTags.EnumerateArray())
          {
            tagsSortedSet.Add(tag.GetString()!);
          }
        }
      }
    }

    return tagsSortedSet;
  }

  internal static Dictionary<string, string?> RootTags(JsonElement document)
  {
    Dictionary<string, string?> tags = new(StringComparer.Ordinal);
    if (!document.TryGetProperty("tags", out JsonElement rootTags))
    {
      return tags;
    }

    foreach (JsonElement tag in rootTags.EnumerateArray())
    {
      tags[tag.GetProperty("name").GetString()!] = tag.TryGetProperty("description", out JsonElement description)
        ? description.GetString()
        : null;
    }

    return tags;
  }
}
