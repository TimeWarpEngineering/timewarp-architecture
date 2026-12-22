#region Purpose
// Publishes [TypedId] structs in the OpenAPI document as the Guid string they are on the wire.
#endregion

#region Design
// The typed-id generator gives each [TypedId] struct a JsonConverter that writes the Guid as a
// string. System.Text.Json schema export cannot see through a custom converter, so the component
// was {} and Nullable<T> of one was {}. Kiota and NSwag then emit object or any for every id
// property.
//
// The schema transformer sets type string, format uuid on a typed id, and type [null, string],
// format uuid on Nullable<T> of one. The converter hides the schema, so a Description attribute
// on the struct is copied here after type and format are set. OpenApiDescription copies a
// Description the generator left blank on every other type and property. The component name
// stays as it is.
//
// A typed id is recognized from what the generator stamps on it, not from a list: the
// TypedIdAttribute it injects, matched by simple name because each assembly that runs the
// generator gets its own internal copy in the platform root namespace (the generator matches the
// same way), and the generated Guid Value property. A [TypedId] type without a Guid Value is not
// generator output and is left alone. The answer per type is cached: the transformer runs for
// every schema in the document.
//
// Registration goes before OpenApiOneOf. ASP.NET runs each schema transformer as its own walk,
// parent first, and the OneOf transformer replaces the union's members with oneOf, which the
// walk does not follow. Registered after it, this transformer never reaches the ids inside
// response DTOs, which is where most of them are.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiTypedId
{
  private const string TypedIdAttributeName = "TypedIdAttribute";
  private const string UuidFormat = "uuid";

  private static readonly ConcurrentDictionary<Type, bool> TypedIds = new();

  internal static void Register(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddSchemaTransformer(TransformSchemaAsync);
  }

  internal static bool IsTypedId(Type type)
  {
    ArgumentNullException.ThrowIfNull(type);
    return TypedIds.GetOrAdd(type, static candidateType =>
      candidateType.IsValueType
      && candidateType.GetCustomAttributes(inherit: false)
        .Any(static attribute => string.Equals(attribute.GetType().Name, TypedIdAttributeName, StringComparison.Ordinal))
      && candidateType.GetProperty("Value", BindingFlags.Public | BindingFlags.Instance)?.PropertyType == typeof(Guid));
  }

  private static Task TransformSchemaAsync
  (
    OpenApiSchema openApiSchema,
    OpenApiSchemaTransformerContext openApiSchemaTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    Type type = openApiSchemaTransformerContext.JsonTypeInfo.Type;
    Type? underlyingType = Nullable.GetUnderlyingType(type);
    if (!IsTypedId(underlyingType ?? type))
    {
      return Task.CompletedTask;
    }

    openApiSchema.Type = underlyingType is null ? JsonSchemaType.String : JsonSchemaType.Null | JsonSchemaType.String;
    openApiSchema.Format = UuidFormat;
    CopyDescription(openApiSchema, underlyingType ?? type);
    return Task.CompletedTask;
  }

  private static void CopyDescription(OpenApiSchema openApiSchema, Type type)
  {
    string? description = type.GetCustomAttributes(inherit: false)
      .OfType<DescriptionAttribute>()
      .Select(static descriptionAttribute => descriptionAttribute.Description)
      .FirstOrDefault(static text => !string.IsNullOrWhiteSpace(text));
    if (description is not null)
    {
      openApiSchema.Description = description;
    }
  }
}
