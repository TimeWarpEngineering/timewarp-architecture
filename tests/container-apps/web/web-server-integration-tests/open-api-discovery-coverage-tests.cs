#region Purpose
// The public web OpenAPI document names health, the tip alias, and every served route that is not an operation.
#endregion

#region Design
// A tiny host, not the full web graph. CommonServerModule is the document pipeline. The opt-in
// flag is what web-server passes. A second host without the flag is the api-server case: those
// routes must stay absent. llms.txt and the discovery skill must name the same excluded paths
// the document lists, because agents read both.
// Liveness is listed from IngressPaths.WebServerAlivePath, the constant the health description
// names, and HealthEndpointPaths.Alive, the path web-server itself serves. The
// real-host route walk is open-api-served-route-coverage-tests.cs.
#endregion

namespace OpenApiDiscoveryCoverage_;

[TestTag("OpenApi")]
internal class Document_Given_
{
  private static readonly string[] ExcludedPaths =
  [
    "/.well-known/mcp/server-card.json",
    "/.well-known/mcp.json",
    "/.well-known/agent-skills/index.json",
    "/.well-known/agent-card.json",
    "/.well-known/agent.json",
    "/.well-known/webmcp.json",
  ];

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
    webApplicationBuilder.Services.AddFastEndpoints(options =>
    {
      options.DisableAutoDiscovery = true;
      options.Assemblies = [typeof(TipGetEndpoint).Assembly];
      options.Filter = type => type.Namespace == typeof(TipGetEndpoint).Namespace
        && type.Name.EndsWith("Endpoint", StringComparison.Ordinal);
    });
    CommonServerModule.AddOpenApi
    (
      webApplicationBuilder.Services,
      "v1",
      "Test API",
      openApiAgentBearer: null,
      documentPublicWebRoutes: true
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

  public static async Task Health_Should_Be_A_Plaintext_Operation()
  {
    JsonElement operation = await OperationAsync("/api/health", "get");

    string description = operation.GetProperty("description").GetString()!;
    description.ShouldContain("text/plain");
    description.ShouldContain("PostgresDbContext");
    description.ShouldContain("Liveness is GET " + IngressPaths.WebServerAlivePath + ".");
    JsonElement responses = operation.GetProperty("responses");
    responses.GetProperty("200").GetProperty("content").TryGetProperty("text/plain", out _).ShouldBeTrue();
    responses.TryGetProperty("503", out _).ShouldBeTrue();
    AssertAnonymous(operation);
  }

  public static async Task TipAlias_Should_Point_At_The_Canonical_Operation()
  {
    JsonElement get = await OperationAsync("/api", "get");
    JsonElement post = await OperationAsync("/api", "post");
    JsonElement canonical = await OperationAsync("/api/tip", "get");

    get.GetProperty("description").GetString()!.ShouldContain("rewrite to /api/tip");
    post.GetProperty("description").GetString()!.ShouldContain("rewrite to /api/tip");
    canonical.GetProperty("description").GetString()!.ShouldContain("rewrite to /api/tip");
    AssertAnonymous(get);
    AssertAnonymous(post);
  }

  public static async Task WellKnown_Documents_Should_Be_Excluded_And_Listed()
  {
    using JsonDocument jsonDocument = await DocumentAsync();
    JsonElement root = jsonDocument.RootElement;
    JsonElement paths = root.GetProperty("paths");
    foreach (string path in ExcludedPaths)
    {
      paths.TryGetProperty(path, out _).ShouldBeFalse();
    }

    string description = root.GetProperty("info").GetProperty("description").GetString()!;
    description.ShouldContain("## Routes outside this document");
    description.ShouldContain("/llms.txt");
    description.ShouldContain("/scalar/v1");
    description.ShouldContain("x-timewarp-excluded-routes");

    JsonElement excluded = root.GetProperty("x-timewarp-excluded-routes");
    HashSet<string> listed = [];
    foreach (JsonElement entry in excluded.EnumerateArray())
    {
      entry.GetProperty("method").GetString().ShouldBe("GET");
      entry.GetProperty("see").GetString().ShouldBe("/llms.txt");
      listed.Add(entry.GetProperty("path").GetString()!);
    }

    listed.SetEquals([.. ExcludedPaths, IngressPaths.WebServerAlivePath, HealthEndpointPaths.Alive])
      .ShouldBeTrue(string.Join(", ", listed));
  }

  public static async Task Liveness_Should_Be_Listed_Not_An_Operation()
  {
    using JsonDocument jsonDocument = await DocumentAsync();
    JsonElement root = jsonDocument.RootElement;
    root.GetProperty("paths").TryGetProperty(IngressPaths.WebServerAlivePath, out _).ShouldBeFalse();

    JsonElement entry = root.GetProperty("x-timewarp-excluded-routes").EnumerateArray()
      .Single(candidate => candidate.GetProperty("path").GetString() == IngressPaths.WebServerAlivePath);
    entry.GetProperty("method").GetString().ShouldBe("GET");
    string reason = entry.GetProperty("reason").GetString()!;
    reason.ShouldContain(HealthEndpointPaths.Alive);
    reason.ShouldContain(IngressPaths.WebServerHealthPath);

    string description = root.GetProperty("info").GetProperty("description").GetString()!;
    description.ShouldContain("`GET " + IngressPaths.WebServerAlivePath + "`");
    description.ShouldContain("`GET " + HealthEndpointPaths.Alive + "`");
    description.ShouldContain("Not listed: Razor pages, static files");
  }

  public static async Task Unlisted_Families_Should_Name_What_The_Route_Walk_Skips()
  {
    using JsonDocument jsonDocument = await DocumentAsync();
    string description = jsonDocument.RootElement.GetProperty("info").GetProperty("description").GetString()!;
    foreach (string family in new[] { "Razor pages", "static files", "Blazor framework routes", "/openapi/v1.json", "/scalar/v1", "Development-only routes" })
    {
      description.ShouldContain(family);
    }
  }

  public static async Task ScalarPage_Should_Load_The_Document()
  {
    using HttpResponseMessage httpResponseMessage = await HttpClient!.GetAsync("/scalar/v1");
    string html = await httpResponseMessage.Content.ReadAsStringAsync();

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    html.ShouldContain("openapi/v1.json");
  }

  public static Task Discovery_Index_Should_Name_The_Same_Exclusion()
  {
    string root = FindRepoRoot();
    string llms = File.ReadAllText
    (
      Path.Combine
      (
        root,
        "source",
        "container-apps",
        "web",
        "projects",
        "web-spa",
        "wwwroot",
        "llms.txt"
      )
    );
    string skill = File.ReadAllText
    (
      Path.Combine
      (
        root,
        "source",
        "container-apps",
        "web",
        "projects",
        "web-spa",
        "wwwroot",
        ".well-known",
        "agent-skills",
        "host-discovery",
        "SKILL.md"
      )
    );

    foreach (string path in ExcludedPaths)
    {
      llms.ShouldContain(path);
      skill.ShouldContain(path);
    }

    llms.ShouldContain("x-timewarp-excluded-routes");
    llms.ShouldContain("/scalar/v1");
    llms.ShouldContain("GET|POST /api");
    llms.ShouldContain(IngressPaths.WebServerAlivePath);
    skill.ShouldContain("x-timewarp-excluded-routes");
    skill.ShouldContain("/scalar/v1");
    return Task.CompletedTask;
  }

  public static async Task Without_The_Opt_In_Should_Omit_Web_Only_Routes()
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder
    (
      new WebApplicationOptions
      {
        EnvironmentName = Environments.Production,
      }
    );
    webApplicationBuilder.WebHost.UseTestServer();
    CommonServerModule.AddOpenApi(webApplicationBuilder.Services, "v1", "Test API");
    WebApplication webApplication = webApplicationBuilder.Build();
    CommonServerModule.UseScalarApiReference(webApplication, "v1", "Test API");
    await webApplication.StartAsync();
    try
    {
      using HttpClient httpClient = webApplication.GetTestClient();
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/openapi/v1.json");
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      using JsonDocument jsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
      JsonElement root = jsonDocument.RootElement;
      bool hasHealth = root.TryGetProperty("paths", out JsonElement paths)
        && paths.TryGetProperty("/api/health", out _);
      hasHealth.ShouldBeFalse();
      root.TryGetProperty("x-timewarp-excluded-routes", out _).ShouldBeFalse();
    }
    finally
    {
      await webApplication.DisposeAsync();
    }
  }

  private static void AssertAnonymous(JsonElement operation)
  {
    if (operation.TryGetProperty("security", out JsonElement security))
    {
      security.GetArrayLength().ShouldBe(0);
    }
  }

  private static async Task<JsonElement> OperationAsync(string path, string method)
  {
    using JsonDocument jsonDocument = await DocumentAsync();
    return jsonDocument.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method).Clone();
  }

  private static async Task<JsonDocument> DocumentAsync()
  {
    using HttpResponseMessage httpResponseMessage = await HttpClient!.GetAsync("/openapi/v1.json");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    return JsonDocument.Parse(json);
  }

  private static string FindRepoRoot()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null)
    {
      if (File.Exists(Path.Combine(directoryInfo.FullName, "source", "Directory.Build.props")))
      {
        return directoryInfo.FullName;
      }

      directoryInfo = directoryInfo.Parent;
    }

    throw new InvalidOperationException("Could not locate repo root from " + AppContext.BaseDirectory);
  }
}

internal sealed class TipGetEndpoint : EndpointWithoutRequest
{
  public override void Configure()
  {
    Get("/api/tip");
    AllowAnonymous();
  }

  public override Task HandleAsync(CancellationToken ct)
  {
    _ = ct;
    return Task.CompletedTask;
  }
}

internal sealed class TipPostEndpoint : EndpointWithoutRequest
{
  public override void Configure()
  {
    Post("/api/tip");
    AllowAnonymous();
  }

  public override Task HandleAsync(CancellationToken ct)
  {
    _ = ct;
    return Task.CompletedTask;
  }
}
