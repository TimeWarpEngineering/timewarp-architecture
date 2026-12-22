#region Purpose
// The OpenAPI document publishes [TypedId] structs as string uuid, and no component schema is untyped.
#endregion

#region Design
// A [TypedId] struct is a Guid string on the wire, but the document published it as
// a description only, and Nullable<T> of one as {}, so Kiota and NSwag emitted object or any.
// The component scan covers every web-server component, so a later type whose converter hides its
// shape fails here: a component must carry type, oneOf, anyOf, allOf, $ref, or enum. The
// PrincipalId, CredentialId, and nullable PrincipalId components are pinned to the exact shape,
// and the session response's principalId must reach a string uuid. AuthenticatorAttachment,
// RegisteredWith and its properties, and the GetRoles totalCount and items properties are pinned
// to the Description attribute text. Those response keys are derived from the types (SchemaKey: the
// full name without dots, nested + as _), because generation renames the app namespace and a
// literal key would name the template's (task 628). The host is the OpenAPI pipeline only: FastEndpoints
// discovers the web-server endpoints. No mediator graph.
// DocumentRootAsync: a transformer guard throws, and the developer exception page carries that
// message on the response this helper reads.
#endregion

namespace OpenApiTypedId_;

[TestTag("OpenApi")]
internal class Document_Given_
{
  private const string ComponentPrefix = "#/components/schemas/";
  private const string PrincipalIdComponent = "TimeWarpIdentityPrincipalId";
  private const string CredentialIdComponent = "TimeWarpIdentityCredentialId";
  private const string NullablePrincipalIdComponent = "SystemNullableOfTimeWarpIdentityPrincipalId";

  private static readonly string[] ShapeKeywords = ["type", "oneOf", "anyOf", "allOf", "$ref", "enum"];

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

  public static async Task No_Component_Schema_Should_Be_Untyped()
  {
    JsonElement schemas = await SchemasAsync();
    List<string> untyped = schemas.EnumerateObject()
      .Where(static schemaJsonProperty => !ShapeKeywords.Any(keyword => schemaJsonProperty.Value.TryGetProperty(keyword, out _)))
      .Select(static schemaJsonProperty => $"{schemaJsonProperty.Name}: {schemaJsonProperty.Value.GetRawText()}")
      .ToList();

    schemas.EnumerateObject().Count().ShouldBeGreaterThan(0);
    untyped.ShouldBeEmpty($"Component schemas with no type, oneOf, anyOf, allOf, $ref, or enum: {string.Join("; ", untyped)}");
  }

  public static async Task Typed_Id_Should_Be_String_Uuid_With_Description()
  {
    JsonElement schemas = await SchemasAsync();
    foreach (string component in new[] { PrincipalIdComponent, CredentialIdComponent })
    {
      JsonElement schema = schemas.GetProperty(component);
      schema.GetProperty("type").GetString().ShouldBe("string", component);
      schema.GetProperty("format").GetString().ShouldBe("uuid", component);
      schema.GetProperty("description").GetString().ShouldNotBeNullOrWhiteSpace(component);
    }
  }

  public static async Task Description_Attribute_Should_Reach_The_Document()
  {
    JsonElement schemas = await SchemasAsync();
    string[][] components =
    [
      ["TimeWarpIdentityAuthenticatorAttachment", "Where the registering authenticator lives relative to the client device."],
      ["TimeWarpIdentityCredentialType", "Kind of authentication material bound to a principal (passkey, agent key, or Entra account)."],
      ["TimeWarpIdentityEntraAcceptedTenant", "An accepted Entra tenant id and the optional primary domain it was resolved from."],
      ["TimeWarpIdentityEntraTenantAcceptanceMode", "Which Entra tenant ids may complete sign-in, link, and bootstrap."],
      ["TimeWarpIdentityPasskeyPromptMode", "Post-Entra passkey prompt policy: dismissible soft banner versus blocking required registration."],
      ["TimeWarpIdentityPrincipalKind", "Class of principal: human user, autonomous agent, or service account."],
      ["TimeWarpIdentityRegisteredWith", "Immutable registration context: attachment, browser family, OS family."],
      ["TimeWarpIdentityTrustTier", "Progressive authorization posture for a principal — identity is cheap; power is paid or earned."],
      ["TimeWarpIdentityAiByokMode", "Whose chat API key Ask uses when the host has not set one."],
    ];
    foreach (string[] component in components)
    {
      schemas.GetProperty(component[0]).GetProperty("description").GetString().ShouldBe(component[1], component[0]);
    }

    JsonElement registered = schemas.GetProperty("TimeWarpIdentityRegisteredWith").GetProperty("properties");
    registered.GetProperty("authenticatorAttachment").GetProperty("description").GetString()
      .ShouldBe("Platform / cross-platform / unknown.");
    registered.GetProperty("browser").GetProperty("description").GetString()
      .ShouldBe("Browser family (\"Chrome\", \"Safari\") or null when not captured.");
    registered.GetProperty("os").GetProperty("description").GetString()
      .ShouldBe("OS family (\"Windows\", \"iOS\") or null when not captured.");
    registered.GetProperty("isUnknown").GetProperty("description").GetString()
      .ShouldBe("True when nothing was captured.");

    const string totalCountDescription = "Gets the total number of items available. This count reflects the total number of items that match the criteria from the data source, not just the number of items in the Items array. Useful for client-side pagination controls.";
    const string itemsDescription = "Gets an array of items of type T. These items represent a subset of data typically corresponding to a specific page or request. This array is intended to be immutable to maintain the integrity and predictability of the response.";
    Type[] pagedResponseTypes =
    [
      typeof(TimeWarp.Architecture.Features.Admin.Roles.GetRoles.Response),
      typeof(TimeWarp.Architecture.Features.Admin.Principals.ListPrincipals.Response),
#if postgres
      typeof(TimeWarp.Architecture.Features.Feedback.ListFeedback.Response),
#endif
    ];
    foreach (string response in pagedResponseTypes.Select(SchemaKey))
    {
      JsonElement properties = schemas.GetProperty(response).GetProperty("properties");
      properties.GetProperty("totalCount").GetProperty("description").GetString().ShouldBe(totalCountDescription, response);
      properties.GetProperty("items").GetProperty("description").GetString().ShouldBe(itemsDescription, response);
    }
  }

  private static string SchemaKey(Type type) =>
    type.FullName!.Replace(".", string.Empty, StringComparison.Ordinal).Replace('+', '_');

  public static async Task Nullable_Typed_Id_Should_Be_Null_Or_String_Uuid()
  {
    JsonElement schema = (await SchemasAsync()).GetProperty(NullablePrincipalIdComponent);

    schema.GetProperty("type").EnumerateArray()
      .Select(static item => item.GetString())
      .Order(StringComparer.Ordinal)
      .ShouldBe(["null", "string"]);
    schema.GetProperty("format").GetString().ShouldBe("uuid");
  }

  public static async Task Every_Principal_Id_Property_Should_Reach_String_Uuid()
  {
    JsonElement schemas = await SchemasAsync();
    List<string> holders = [];
    List<string> untyped = [];
    foreach (JsonProperty componentJsonProperty in schemas.EnumerateObject())
    {
      if (!componentJsonProperty.Value.TryGetProperty("properties", out JsonElement properties)
        || !properties.TryGetProperty("principalId", out JsonElement principalId))
      {
        continue;
      }

      holders.Add(componentJsonProperty.Name);
      if (!ReachesStringUuid(schemas, principalId))
      {
        untyped.Add($"{componentJsonProperty.Name}.principalId: {principalId.GetRawText()}");
      }
    }

    holders.ShouldNotBeEmpty("No component has a principalId property.");
    untyped.ShouldBeEmpty($"principalId properties that are not string uuid: {string.Join("; ", untyped)}");
  }

  private static bool ReachesStringUuid(JsonElement schemas, JsonElement schema)
  {
    if (schema.TryGetProperty("$ref", out JsonElement reference))
    {
      string name = reference.GetString()!;
      return name.StartsWith(ComponentPrefix, StringComparison.Ordinal)
        && ReachesStringUuid(schemas, schemas.GetProperty(name[ComponentPrefix.Length..]));
    }

    foreach (string union in new[] { "oneOf", "anyOf" })
    {
      if (schema.TryGetProperty(union, out JsonElement arms))
      {
        List<JsonElement> typed = arms.EnumerateArray().Where(static arm => !IsNullOnly(arm)).ToList();
        return typed.Count > 0 && typed.All(arm => ReachesStringUuid(schemas, arm));
      }
    }

    return schema.TryGetProperty("format", out JsonElement format)
      && format.GetString() == "uuid"
      && schema.TryGetProperty("type", out JsonElement type)
      && (type.ValueKind == JsonValueKind.String
        ? type.GetString() == "string"
        : type.EnumerateArray().Any(static item => item.GetString() == "string"));
  }

  private static bool IsNullOnly(JsonElement schema) =>
    schema.TryGetProperty("type", out JsonElement type)
    && type.ValueKind == JsonValueKind.String
    && type.GetString() == "null";

  private static async Task<JsonElement> SchemasAsync() =>
    (await DocumentRootAsync()).GetProperty("components").GetProperty("schemas");

  private static async Task<JsonElement> DocumentRootAsync()
  {
    using HttpResponseMessage httpResponseMessage = await HttpClient!.GetAsync("/openapi/v1.json");
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, json[..Math.Min(json.Length, 2000)]);
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.Clone();
  }
}
