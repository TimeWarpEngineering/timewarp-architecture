#region Purpose
// Copies a contract property's [Example] onto its OpenAPI schema.
#endregion

#region Design
// The example is contract text a tool reads, so it lives in ExampleAttribute (foundation-contracts),
// not an XML <example> (task 562-002). The value is written as a JSON string, the shape a Guid,
// date, or text member has on the wire. A schema that already has examples keeps them. A property
// that will be a $ref gets x-ref-example metadata instead, the key FastEndpoints writes and
// AddOpenApiSchemaByReference reads onto the reference, the same split OpenApiDescription uses
// for x-ref-description. Registration is before OpenApiOneOf, because a schema transformer after
// it never reaches the types inside a response.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiExample
{
  private const string SchemaIdKey = "x-schema-id";
  private const string RefExampleKey = "x-ref-example";

  internal static void Register(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddSchemaTransformer(TransformSchemaAsync);
  }

  private static Task TransformSchemaAsync
  (
    OpenApiSchema openApiSchema,
    OpenApiSchemaTransformerContext openApiSchemaTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    if (openApiSchemaTransformerContext.JsonPropertyInfo?.AttributeProvider is not PropertyInfo propertyInfo
      || propertyInfo.GetCustomAttribute<ExampleAttribute>(inherit: true) is not { } exampleAttribute)
    {
      return Task.CompletedTask;
    }

    JsonNode valueJsonNode = JsonValue.Create(exampleAttribute.Value);
    bool isReference = openApiSchema.Metadata?.TryGetValue(SchemaIdKey, out object? id) == true
      && id is string { Length: > 0 };
    if (isReference)
    {
      openApiSchema.Metadata![RefExampleKey] = valueJsonNode;
    }
    else if (openApiSchema.Examples is not { Count: > 0 })
    {
      openApiSchema.Examples = [valueJsonNode];
    }

    return Task.CompletedTask;
  }
}
