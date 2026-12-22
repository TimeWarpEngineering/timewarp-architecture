#region Purpose
// Copies a Description attribute onto an OpenAPI schema the generator left blank.
#endregion

#region Design
// Microsoft.AspNetCore.OpenApi writes a type-level Description onto the component schema while it
// builds the JSON schema, and a property-level Description onto an inline schema or onto
// x-ref-description when that property will be a $ref. AddOpenApiSchemaByReference reads
// x-ref-description onto the reference after the schema transformers finish, which is the sibling
// description next to $ref. FastEndpoints' XML summary lookup finds no .xml beside an assembly
// (Directory.Build.props), so the attribute is the only text. A [TypedId] converter hides the
// schema, so OpenApiTypedId copies that struct's attribute after it sets type and format. This transformer runs after that copy and fills whatever is still
// blank: the type onto its schema, a property onto an inline schema, or x-ref-description on a
// $ref. That is the path a library component and a ListResponse property use when generation did
// not write the attribute. Registration is before OpenApiOneOf, because a schema transformer after
// it never reaches the types inside a response.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiDescription
{
  private const string SchemaIdKey = "x-schema-id";
  private const string RefDescriptionKey = "x-ref-description";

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
    if (openApiSchemaTransformerContext.JsonPropertyInfo?.AttributeProvider is PropertyInfo propertyInfo)
    {
      ApplyProperty(openApiSchema, Text(propertyInfo.GetCustomAttributes(inherit: true)));
    }

    if (string.IsNullOrWhiteSpace(openApiSchema.Description))
    {
      Type type = Nullable.GetUnderlyingType(openApiSchemaTransformerContext.JsonTypeInfo.Type) ?? openApiSchemaTransformerContext.JsonTypeInfo.Type;
      string? typeDescription = Text(type.GetCustomAttributes(inherit: false));
      if (typeDescription is not null)
      {
        openApiSchema.Description = typeDescription;
      }
    }

    return Task.CompletedTask;
  }

  private static void ApplyProperty(OpenApiSchema openApiSchema, string? description)
  {
    if (description is null)
    {
      return;
    }

    bool isReference = openApiSchema.Metadata?.TryGetValue(SchemaIdKey, out object? id) == true
      && id is string { Length: > 0 };
    if (isReference)
    {
      openApiSchema.Metadata![RefDescriptionKey] = description;
      return;
    }

    openApiSchema.Description = description;
  }

  private static string? Text(object[] attributes) =>
    attributes
      .OfType<DescriptionAttribute>()
      .Select(static descriptionAttribute => descriptionAttribute.Description)
      .FirstOrDefault(static text => !string.IsNullOrWhiteSpace(text));
}
