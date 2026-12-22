#region Purpose
// DELETE /api/admin/roles/{roleId} is published without a required request body.
#endregion

#region Design
// The role id is the path parameter and the whole request: no body and no query parameter,
// matching GetRole. The user id is not part of the request. A bodyless DELETE (clear chat target) stays
// bodyless.
// Two probe DELETE endpoints in this file cover the other transformer branches: nullable leftover
// scalars become optional query parameters, and a leftover collection keeps the body with
// required false. The host is the OpenAPI pipeline only: FastEndpoints discovers the generated
// endpoints plus the probes, and CommonServerModule.AddOpenApi runs the document transformers.
// No mediator graph.
#endregion

namespace OpenApiDeleteRequestBody_;

[TestTag("OpenApi")]
internal class DeleteRoles_Given_
{
  private static readonly HashSet<string> EndpointNames = new(StringComparer.Ordinal)
  {
    "DeleteRoleEndpoint",
    "GetRoleEndpoint",
    "ClearUserChatTargetEndpoint",
    nameof(DeleteProbeOptionalEndpoint),
    nameof(DeleteProbePayloadEndpoint),
  };

  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<DeleteRoles_Given_>();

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
      endpointDiscoveryOptions.Assemblies = [typeof(Program).Assembly, typeof(DeleteProbeOptionalEndpoint).Assembly];
      endpointDiscoveryOptions.Filter = type => EndpointNames.Contains(type.Name)
        && (type.Assembly == typeof(Program).Assembly
          || type.Namespace == typeof(DeleteProbeOptionalEndpoint).Namespace);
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

  public static async Task DeleteRole_Should_Omit_RequestBody_And_Publish_Only_The_Path_Id()
  {
    JsonElement operation = await OperationAsync("/api/admin/roles/{roleId}", "delete");
    operation.TryGetProperty("requestBody", out _).ShouldBeFalse();

    JsonElement roleId = Parameter(operation, "roleId", "path");
    roleId.TryGetProperty("required", out JsonElement roleRequired).ShouldBeTrue();
    roleRequired.GetBoolean().ShouldBeTrue();

    ParameterNames(operation).ShouldBe(["path:roleId"]);
  }

  public static async Task GetRole_Should_Publish_Only_The_Path_Id()
  {
    JsonElement operation = await OperationAsync("/api/admin/roles/{roleId}", "get");
    operation.TryGetProperty("requestBody", out _).ShouldBeFalse();
    ParameterNames(operation).ShouldBe(["path:roleId"]);
  }

  public static async Task ClearUserChatTarget_Should_Stay_Without_A_Body()
  {
    JsonElement operation = await OperationAsync("/api/users/current/chat-target", "delete");
    operation.TryGetProperty("requestBody", out _).ShouldBeFalse();
  }

  public static async Task Optional_Scalars_Should_Publish_Optional_Query_Parameters()
  {
    JsonElement operation = await OperationAsync(DeleteProbeOptionalEndpoint.Route, "delete");
    operation.TryGetProperty("requestBody", out _).ShouldBeFalse();

    IsRequired(Parameter(operation, "roleId", "path")).ShouldBeTrue();
    IsRequired(Parameter(operation, "limit", "query")).ShouldBeFalse();
    IsRequired(Parameter(operation, "note", "query")).ShouldBeFalse();
  }

  public static async Task Collection_Property_Should_Keep_An_Optional_RequestBody()
  {
    JsonElement operation = await OperationAsync(DeleteProbePayloadEndpoint.Route, "delete");
    operation.TryGetProperty("requestBody", out JsonElement requestBody).ShouldBeTrue();
    IsRequired(requestBody).ShouldBeFalse();
    Parameter(operation, "roleId", "path");
  }

  private static List<string> ParameterNames(JsonElement operation) =>
    [.. operation.GetProperty("parameters").EnumerateArray()
      .Select(static item => $"{item.GetProperty("in").GetString()}:{item.GetProperty("name").GetString()}")];

  private static bool IsRequired(JsonElement element) =>
    element.TryGetProperty("required", out JsonElement required) && required.GetBoolean();

  private static JsonElement Parameter(JsonElement operation, string name, string location)
  {
    JsonElement parameters = operation.GetProperty("parameters");
    foreach (JsonElement parameter in parameters.EnumerateArray())
    {
      string parameterName = parameter.GetProperty("name").GetString() ?? string.Empty;
      string parameterIn = parameter.GetProperty("in").GetString() ?? string.Empty;
      if (string.Equals(parameterName, name, StringComparison.OrdinalIgnoreCase)
        && string.Equals(parameterIn, location, StringComparison.OrdinalIgnoreCase))
      {
        return parameter;
      }
    }

    string known = string.Join
    (
      ", ",
      parameters.EnumerateArray().Select(static item =>
        $"{item.GetProperty("in").GetString()}:{item.GetProperty("name").GetString()}")
    );
    throw new InvalidOperationException($"Missing {location} parameter {name}. Parameters: {known}");
  }

  private static async Task<JsonElement> OperationAsync(string path, string method)
  {
    using HttpResponseMessage httpResponseMessage = await HttpClient!.GetAsync("/openapi/v1.json");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    JsonElement paths = jsonDocument.RootElement.GetProperty("paths");
    foreach (JsonProperty itemJsonProperty in paths.EnumerateObject())
    {
      if (string.Equals(itemJsonProperty.Name, path, StringComparison.OrdinalIgnoreCase)
        && itemJsonProperty.Value.TryGetProperty(method, out JsonElement operation))
      {
        return operation.Clone();
      }
    }

    string known = string.Join(", ", paths.EnumerateObject().Select(static jsonProperty => jsonProperty.Name));
    throw new InvalidOperationException($"Missing {method} {path}. Paths: {known}");
  }
}

internal sealed class DeleteProbeOptionalRequest
{
  public RoleId RoleId { get; set; }
  public int? Limit { get; set; }
  public string? Note { get; set; }
}

internal sealed class DeleteProbeOptionalEndpoint : Endpoint<DeleteProbeOptionalRequest>
{
  internal const string Route = "/probe/delete-optional/{roleId}";

  public override void Configure()
  {
    Delete(Route);
    AllowAnonymous();
  }

  public override Task HandleAsync(DeleteProbeOptionalRequest req, CancellationToken ct)
  {
    _ = req;
    _ = ct;
    return Task.CompletedTask;
  }
}

internal sealed class DeleteProbePayloadRequest
{
  public RoleId RoleId { get; set; }
  public IReadOnlyList<Guid> Items { get; set; } = [];
}

internal sealed class DeleteProbePayloadEndpoint : Endpoint<DeleteProbePayloadRequest>
{
  internal const string Route = "/probe/delete-payload/{roleId}";

  public override void Configure()
  {
    Delete(Route);
    AllowAnonymous();
  }

  public override Task HandleAsync(DeleteProbePayloadRequest req, CancellationToken ct)
  {
    _ = req;
    _ = ct;
    return Task.CompletedTask;
  }
}
