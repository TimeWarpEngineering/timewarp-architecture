#region Purpose
// Drops required request bodies from DELETE operations in the OpenAPI document.
#endregion

#region Design
// HttpApiService sends no body for DELETE. Non-route values travel on the query string
// (IQueryStringRouteProvider). FastEndpoints.OpenApi promotes unbound properties to query
// parameters only for GET and HEAD, so a DELETE command with a non-route property is published
// as requestBody.required with */* and application/json. Contracts cannot take a FastEndpoints
// [QueryParam]: web-contracts does not reference that package. This transformer runs after the
// FastEndpoints operation transformer, moves leftover scalar properties to query parameters, and
// removes the body. A leftover object or collection stays, with required set to false, so a real
// payload is not rewritten into query parameters. A nullable leftover scalar is an optional query
// parameter. Each query schema comes from the matching body property. SchemaFor is the fallback
// when no body property matches: it maps the scalar CLR types, and an enum is a plain string with
// no values because the enum wire format belongs to the app's JSON options.
// QueryProperties: Scalar properties that are not route parameters. Null when any leftover property
// is a complex object or collection, which must not be rewritten as a query parameter.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiDeleteRequestBody
{
  internal static void Register(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddOperationTransformer(TransformAsync);
  }

  private static Task TransformAsync
  (
    OpenApiOperation openApiOperation,
    OpenApiOperationTransformerContext openApiOperationTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    if (!string.Equals(openApiOperationTransformerContext.Description.HttpMethod, "DELETE", StringComparison.OrdinalIgnoreCase))
    {
      return Task.CompletedTask;
    }

    if (openApiOperation.RequestBody is null)
    {
      return Task.CompletedTask;
    }

    EndpointDefinition? endpointDefinition = openApiOperationTransformerContext.Description.ActionDescriptor.EndpointMetadata
      .OfType<EndpointDefinition>()
      .FirstOrDefault();
    if (endpointDefinition is null)
    {
      return Task.CompletedTask;
    }

    HashSet<string> routeNames = RouteNames(endpointDefinition, openApiOperationTransformerContext.Description.RelativePath);
    List<PropertyInfo>? queryProperties = QueryProperties(endpointDefinition.ReqDtoType, routeNames);
    if (queryProperties is null)
    {
      if (openApiOperation.RequestBody is OpenApiRequestBody openApiRequestBody)
      {
        openApiRequestBody.Required = false;
      }

      return Task.CompletedTask;
    }

    if (openApiOperation.Parameters?.IsReadOnly != false)
    {
      openApiOperation.Parameters = openApiOperation.Parameters is null
        ? []
        : [.. openApiOperation.Parameters];
    }

    foreach (PropertyInfo propertyInfo in queryProperties)
    {
      string name = QueryName(propertyInfo);
      if (HasParameter(openApiOperation, name))
      {
        continue;
      }

      openApiOperation.Parameters.Add
      (
        new OpenApiParameter
        {
          Name = name,
          In = ParameterLocation.Query,
          Required = !IsOptional(propertyInfo),
          Schema = BodyPropertySchema(openApiOperation, propertyInfo.Name, name) ?? SchemaFor(propertyInfo.PropertyType)
        }
      );
    }

    openApiOperation.RequestBody = null;
    return Task.CompletedTask;
  }

  private static List<PropertyInfo>? QueryProperties(Type requestType, HashSet<string> routeNames)
  {
    List<PropertyInfo> properties = [];
    foreach (PropertyInfo propertyInfo in requestType.GetProperties(BindingFlags.Instance | BindingFlags.Public))
    {
      if (propertyInfo.GetIndexParameters().Length != 0 || propertyInfo.GetMethod?.IsPublic != true)
      {
        continue;
      }

      if (propertyInfo.SetMethod?.IsPublic != true)
      {
        continue;
      }

      JsonIgnoreAttribute? ignoredJsonIgnoreAttribute = propertyInfo.GetCustomAttribute<JsonIgnoreAttribute>();
      if (ignoredJsonIgnoreAttribute is { Condition: JsonIgnoreCondition.Always })
      {
        continue;
      }

      if (routeNames.Contains(propertyInfo.Name))
      {
        continue;
      }

      if (!IsScalar(propertyInfo.PropertyType))
      {
        return null;
      }

      properties.Add(propertyInfo);
    }

    return properties;
  }

  private static HashSet<string> RouteNames(EndpointDefinition endpointDefinition, string? relativePath)
  {
    HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);
    foreach (string route in endpointDefinition.Routes)
    {
      AddRouteNames(names, route);
    }

    AddRouteNames(names, relativePath);
    return names;
  }

  private static void AddRouteNames(HashSet<string> names, string? route)
  {
    if (string.IsNullOrEmpty(route))
    {
      return;
    }

    int start = -1;
    for (int index = 0; index < route.Length; index++)
    {
      char character = route[index];
      if (character == '{')
      {
        start = index + 1;
        continue;
      }

      if (character != '}' || start < 0)
      {
        continue;
      }

      string token = route[start..index];
      int colon = token.IndexOf(':', StringComparison.Ordinal);
      if (colon >= 0)
      {
        token = token[..colon];
      }

      int equals = token.IndexOf('=', StringComparison.Ordinal);
      if (equals >= 0)
      {
        token = token[..equals];
      }

      token = token.Trim().TrimStart('*').TrimEnd('?');
      if (token.Length > 0)
      {
        names.Add(token);
      }

      start = -1;
    }
  }

  private static bool HasParameter(OpenApiOperation openApiOperation, string name)
  {
    if (openApiOperation.Parameters is null)
    {
      return false;
    }

    foreach (IOpenApiParameter openApiParameter in openApiOperation.Parameters)
    {
      if (string.Equals(openApiParameter.Name, name, StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }
    }

    return false;
  }

  private static string QueryName(PropertyInfo propertyInfo)
  {
    JsonPropertyNameAttribute? namedJsonPropertyNameAttribute = propertyInfo.GetCustomAttribute<JsonPropertyNameAttribute>();
    return namedJsonPropertyNameAttribute?.Name ?? JsonNamingPolicy.CamelCase.ConvertName(propertyInfo.Name);
  }

  private static bool IsOptional(PropertyInfo propertyInfo)
  {
    if (Nullable.GetUnderlyingType(propertyInfo.PropertyType) is not null)
    {
      return true;
    }

    if (!propertyInfo.PropertyType.IsValueType)
    {
      NullabilityInfo nullabilityInfo = new NullabilityInfoContext().Create(propertyInfo);
      return nullabilityInfo.WriteState == NullabilityState.Nullable;
    }

    return false;
  }

  private static bool IsScalar(Type type)
  {
    Type underlyingType = Nullable.GetUnderlyingType(type) ?? type;
    return underlyingType.IsPrimitive
      || underlyingType.IsEnum
      || underlyingType == typeof(string)
      || underlyingType == typeof(Guid)
      || underlyingType == typeof(decimal)
      || underlyingType == typeof(DateTime)
      || underlyingType == typeof(DateTimeOffset)
      || underlyingType == typeof(DateOnly)
      || underlyingType == typeof(TimeOnly)
      || underlyingType == typeof(TimeSpan)
      || underlyingType == typeof(Uri);
  }

  private static IOpenApiSchema? BodyPropertySchema(OpenApiOperation openApiOperation, string clrName, string queryName)
  {
    if (openApiOperation.RequestBody is not OpenApiRequestBody openApiRequestBody || openApiRequestBody.Content is null)
    {
      return null;
    }

    foreach (OpenApiMediaType openApiMediaType in openApiRequestBody.Content.Values)
    {
      OpenApiSchema? openApiSchema = Resolve(openApiMediaType.Schema);
      if (openApiSchema?.Properties is null)
      {
        continue;
      }

      foreach (KeyValuePair<string, IOpenApiSchema> propertyKeyValuePair in openApiSchema.Properties)
      {
        if (string.Equals(propertyKeyValuePair.Key, queryName, StringComparison.OrdinalIgnoreCase)
          || string.Equals(propertyKeyValuePair.Key, clrName, StringComparison.OrdinalIgnoreCase))
        {
          return propertyKeyValuePair.Value;
        }
      }
    }

    return null;
  }

  private static OpenApiSchema? Resolve(IOpenApiSchema? openApiSchema, int depth = 0)
  {
    if (openApiSchema is null || depth > 8)
    {
      return null;
    }

    if (openApiSchema is OpenApiSchema concreteOpenApiSchema)
    {
      return concreteOpenApiSchema;
    }

    if (openApiSchema is OpenApiSchemaReference openApiSchemaReference)
    {
      return Resolve(openApiSchemaReference.Target, depth + 1);
    }

    return null;
  }

  private static OpenApiSchema SchemaFor(Type type)
  {
    Type underlyingType = Nullable.GetUnderlyingType(type) ?? type;
    if (underlyingType == typeof(Guid))
    {
      return new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" };
    }

    if (underlyingType == typeof(Uri))
    {
      return new OpenApiSchema { Type = JsonSchemaType.String, Format = "uri" };
    }

    if (underlyingType == typeof(DateTime) || underlyingType == typeof(DateTimeOffset))
    {
      return new OpenApiSchema { Type = JsonSchemaType.String, Format = "date-time" };
    }

    if (underlyingType == typeof(DateOnly))
    {
      return new OpenApiSchema { Type = JsonSchemaType.String, Format = "date" };
    }

    if (underlyingType == typeof(TimeOnly))
    {
      return new OpenApiSchema { Type = JsonSchemaType.String, Format = "time" };
    }

    if (underlyingType == typeof(bool))
    {
      return new OpenApiSchema { Type = JsonSchemaType.Boolean };
    }

    if (underlyingType == typeof(byte)
      || underlyingType == typeof(sbyte)
      || underlyingType == typeof(short)
      || underlyingType == typeof(ushort)
      || underlyingType == typeof(int)
      || underlyingType == typeof(uint)
      || underlyingType == typeof(long)
      || underlyingType == typeof(ulong))
    {
      return new OpenApiSchema { Type = JsonSchemaType.Integer };
    }

    if (underlyingType == typeof(float) || underlyingType == typeof(double) || underlyingType == typeof(decimal))
    {
      return new OpenApiSchema { Type = JsonSchemaType.Number };
    }

    return new OpenApiSchema { Type = JsonSchemaType.String };
  }
}
