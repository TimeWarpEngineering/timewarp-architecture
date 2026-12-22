#region Purpose
// The OpenAPI document publishes file uploads and downloads as binary bodies, never as JSON.
#endregion

#region Design
// POST /api/feedback/attachments published each accepted image type with the JSON
// command, and GET /api/feedback/attachments/{feedbackAttachmentId} published 200 as application/json,
// so a generated client POSTed JSON and JSON-parsed an image. The feedback operations are pinned
// to the exact shape: binary per media type, the required X-File-Name header with its limit, the
// 413 problem, and Content-Disposition on the download. The scan starts from endpoint metadata,
// not the document: every endpoint whose request or response type carries a Stream must publish
// no JSON body on that side, so the next file endpoint cannot regress. The host is the OpenAPI
// pipeline only: FastEndpoints discovers the web-server endpoints. No mediator graph.
// DocumentRootAsync: a transformer guard throws, and the developer exception page carries that
// message on the response this helper reads.
#endregion

namespace OpenApiBinaryContent_;

[TestTag("OpenApi")]
internal partial class Document_Given_
{
  private const string UploadPath = "/api/feedback/attachments";
  private const string DownloadPath = "/api/feedback/attachments/{feedbackAttachmentId}";
  private const string ProblemJson = "application/problem+json";
  private const string ProblemSchema = "#/components/schemas/TimeWarpFoundationTypesSharedProblemDetails";
  private const string StreamComponent = "SystemIOStream";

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
    CommonServerModule.AddOpenApi(webApplicationBuilder.Services, "v1", "Test API", openApiAgentBearer: null);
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

  public static async Task Upload_Should_Publish_A_Binary_Body_Per_Allowed_Type()
  {
    JsonElement requestBody = (await OperationAsync(UploadPath, "post")).GetProperty("requestBody");
    requestBody.GetProperty("required").GetBoolean().ShouldBeTrue();

    JsonElement content = requestBody.GetProperty("content");
    MediaTypes(content).ShouldBe(FeedbackAttachmentRules.AllowedContentTypes, ignoreOrder: true);
    foreach (JsonProperty mediaTypeJsonProperty in content.EnumerateObject())
    {
      IsBinary(mediaTypeJsonProperty.Value.GetProperty("schema")).ShouldBeTrue($"{mediaTypeJsonProperty.Name} is not string binary.");
    }
  }

  public static async Task Upload_Should_Require_The_File_Name_Header_With_Its_Limit()
  {
    JsonElement operation = await OperationAsync(UploadPath, "post");
    JsonElement header = operation.GetProperty("parameters").EnumerateArray()
      .Single(static parameter => parameter.GetProperty("in").GetString() == "header"
        && parameter.GetProperty("name").GetString() == FileUploadHeaders.FileName);

    header.GetProperty("required").GetBoolean().ShouldBeTrue();
    header.GetProperty("schema").GetProperty("type").GetString().ShouldBe("string");
    header.GetProperty("description").GetString()!
      .ShouldContain($"At most {FeedbackAttachmentRules.MaxFileNameLength} characters after decoding");
  }

  public static async Task Upload_Should_Publish_The_413_Problem()
  {
    JsonElement tooLarge = (await OperationAsync(UploadPath, "post")).GetProperty("responses").GetProperty("413");

    tooLarge.GetProperty("description").GetString()!.ShouldContain($"{FeedbackAttachmentRules.MaxBytes} bytes");
    tooLarge.GetProperty("content").GetProperty(ProblemJson).GetProperty("schema").GetProperty("$ref").GetString()
      .ShouldBe(ProblemSchema);
  }

  public static async Task Download_Should_Publish_Binary_Content_Per_Allowed_Type()
  {
    JsonElement success = (await OperationAsync(DownloadPath, "get")).GetProperty("responses").GetProperty("200");

    JsonElement content = success.GetProperty("content");
    MediaTypes(content).ShouldBe(FeedbackAttachmentRules.AllowedContentTypes, ignoreOrder: true);
    foreach (JsonProperty mediaTypeJsonProperty in content.EnumerateObject())
    {
      IsBinary(mediaTypeJsonProperty.Value.GetProperty("schema")).ShouldBeTrue($"{mediaTypeJsonProperty.Name} is not string binary.");
    }

    JsonElement disposition = success.GetProperty("headers").GetProperty("Content-Disposition");
    disposition.GetProperty("required").GetBoolean().ShouldBeTrue();
    disposition.GetProperty("schema").GetProperty("type").GetString().ShouldBe("string");
  }

  public static async Task No_Stream_Operation_Should_Publish_Json()
  {
    JsonElement paths = (await DocumentRootAsync()).GetProperty("paths");
    List<string> checkedOperations = [];
    List<string> json = [];
    foreach (RouteEndpoint routeEndpoint in ((IEndpointRouteBuilder)WebApplication!).DataSources
      .SelectMany(static endpointDataSource => endpointDataSource.Endpoints)
      .OfType<RouteEndpoint>())
    {
      EndpointDefinition? endpointDefinition = routeEndpoint.Metadata.GetMetadata<EndpointDefinition>();
      bool streamRequest = endpointDefinition is not null && HasStream(endpointDefinition.ReqDtoType);
      bool streamResponse = endpointDefinition is not null && SuccessArms(endpointDefinition.ResDtoType).Any(HasStream);
      if (!streamRequest && !streamResponse)
      {
        continue;
      }

      string path = RouteConstraint().Replace("/" + routeEndpoint.RoutePattern.RawText!.TrimStart('/'), "{$1}");
      foreach (string method in routeEndpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [])
      {
        string label = $"{method} {path}";
        checkedOperations.Add(label);
        if (!TryGetOperation(paths, path, method.ToLowerInvariant(), out JsonElement operation))
        {
          json.Add($"{label} (not in the document)");
          continue;
        }

        if (streamRequest
          && operation.TryGetProperty("requestBody", out JsonElement requestBody)
          && HasJson(requestBody))
        {
          json.Add($"{label} request");
        }

        if (streamResponse)
        {
          foreach (JsonProperty responseJsonProperty in operation.GetProperty("responses").EnumerateObject())
          {
            if (responseJsonProperty.Name.StartsWith('2', StringComparison.Ordinal) && HasJson(responseJsonProperty.Value))
            {
              json.Add($"{label} {responseJsonProperty.Name}");
            }
          }
        }
      }
    }

    checkedOperations.Count.ShouldBeGreaterThan(1, "No endpoint whose request or response carries a Stream was found.");
    json.ShouldBeEmpty($"Stream bodies published as JSON: {string.Join(", ", json)}");
  }

  public static async Task No_Component_Should_Describe_A_Stream()
  {
    JsonElement schemas = (await DocumentRootAsync()).GetProperty("components").GetProperty("schemas");
    List<string> carriers = [];
    foreach (JsonProperty schemaJsonProperty in schemas.EnumerateObject())
    {
      if (schemaJsonProperty.Name == StreamComponent || schemaJsonProperty.Value.GetRawText().Contains($"/{StreamComponent}\"", StringComparison.Ordinal))
      {
        carriers.Add(schemaJsonProperty.Name);
      }
    }

    carriers.ShouldBeEmpty($"Components that describe a Stream as JSON: {string.Join(", ", carriers)}");
  }

  private static List<string> MediaTypes(JsonElement content) =>
    [.. content.EnumerateObject().Select(static mediaTypeJsonProperty => mediaTypeJsonProperty.Name)];

  private static bool IsBinary(JsonElement schema) =>
    schema.TryGetProperty("type", out JsonElement type)
    && type.GetString() == "string"
    && schema.TryGetProperty("format", out JsonElement format)
    && format.GetString() == "binary";

  private static bool HasJson(JsonElement body) =>
    body.TryGetProperty("content", out JsonElement content)
    && content.EnumerateObject().Any(static mediaTypeJsonProperty => IsJson(mediaTypeJsonProperty.Name));

  private static bool IsJson(string mediaType) =>
    mediaType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase)
    || mediaType.Contains("+json", StringComparison.OrdinalIgnoreCase)
    || string.Equals(mediaType, "*/*", StringComparison.Ordinal);

  private static bool HasStream(Type? type) =>
    type?.GetProperties(BindingFlags.Instance | BindingFlags.Public)
      .Any(static propertyInfo => typeof(Stream).IsAssignableFrom(propertyInfo.PropertyType)) == true;

  private static IEnumerable<Type> SuccessArms(Type? type)
  {
    for (Type? currentType = type; currentType is not null; currentType = currentType.BaseType)
    {
      if (currentType.IsGenericType
        && string.Equals(currentType.Namespace, typeof(IOneOf).Namespace, StringComparison.Ordinal))
      {
        return currentType.GetGenericArguments().Where(static armType => armType != typeof(SharedProblemDetails));
      }
    }

    return type is null ? [] : [type];
  }

  [GeneratedRegex(@"\{([^}:=?]+)[^}]*\}")]
  private static partial Regex RouteConstraint();

  private static async Task<JsonElement> OperationAsync(string path, string method)
  {
    JsonElement paths = (await DocumentRootAsync()).GetProperty("paths");
    if (TryGetOperation(paths, path, method, out JsonElement operation))
    {
      return operation;
    }

    string known = string.Join(", ", paths.EnumerateObject().Select(static jsonProperty => jsonProperty.Name));
    throw new InvalidOperationException($"Missing {method} {path}. Paths: {known}");
  }

  private static bool TryGetOperation(JsonElement paths, string path, string method, out JsonElement operation)
  {
    foreach (JsonProperty itemJsonProperty in paths.EnumerateObject())
    {
      if (string.Equals(itemJsonProperty.Name, path, StringComparison.OrdinalIgnoreCase)
        && itemJsonProperty.Value.TryGetProperty(method, out operation))
      {
        operation = operation.Clone();
        return true;
      }
    }

    operation = default;
    return false;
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
