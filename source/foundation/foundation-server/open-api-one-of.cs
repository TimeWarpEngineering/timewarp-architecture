#region Purpose
// Publishes OneOf unions in the OpenAPI document as their wire shape, not the OneOf struct.
#endregion

#region Design
// Contract endpoints declare OneOf<Response, SharedProblemDetails> as the FastEndpoints response
// type. System.Text.Json schema export describes the OneOf struct itself, so each endpoint added a
// OneOfOneOfOf… component with value, index, isT0…, and asT0… members. No client ever receives
// that object: BaseFastEndpoint writes success as bare Response with 200 and application/json,
// and failure as SharedProblemDetails with application/problem+json and the problem's status.
//
// Three hooks, all registered after the FastEndpoints transformers:
// CreateSchemaReferenceId returns null for a OneOf type, so no component is registered and
//   the union is inlined at each use. Other types keep the FastEndpoints names.
// The schema transformer replaces a OneOf schema with oneOf over its asT0… member schemas.
//   The FastEndpoints transformers have already run on those members, and reference resolution
//   walks oneOf, so each arm stays a $ref to the component of its type. A OneOf schema without
//   its asT members throws, naming the type. A DTO property typed as a OneOf
//   gets the same oneOf. The contract JSON options register no OneOf converter, and the default
//   serializer throws on the inactive AsT getter, so the response union is the only OneOf on the
//   wire today; the property rule keeps the document free of wrappers either way.
// The operation transformer splits a response union that contains SharedProblemDetails. The
//   2xx content keeps the success arm, or oneOf over the success arms when there are several.
//   The problem arm is published under application/problem+json: on a 4xx or 5xx response that
//   already lists that media type, and on default when the operation has none, because the status
//   is whatever the handler put on the problem (400 when it sets none). An endpoint whose union
//   has a problem arm but no matching union at 2xx throws, naming the endpoint.
//
// Both guards throw rather than log. A serializer naming change or a OneOf package change would
// otherwise publish the wrapper again with no diagnostic. The throw makes /openapi/{doc}.json
// return 500 with the cause, and the OpenApiOneOf_ tests fail on it, instead of the document
// quietly drifting from the wire.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiOneOf
{
  private const string ProblemJson = "application/problem+json";
  private const string DefaultResponse = "default";

  internal static void Register(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    Func<JsonTypeInfo, string?> createSchemaReferenceId = openApiOptions.CreateSchemaReferenceId;
    openApiOptions.CreateSchemaReferenceId = jsonTypeInfo =>
      Arms(jsonTypeInfo.Type) is null ? createSchemaReferenceId(jsonTypeInfo) : null;
    openApiOptions.AddSchemaTransformer(TransformSchemaAsync);
    openApiOptions.AddOperationTransformer(TransformOperationAsync);
  }

  internal static Type[]? Arms(Type? type)
  {
    type = type is null ? null : Nullable.GetUnderlyingType(type) ?? type;
    if (type is null || !typeof(IOneOf).IsAssignableFrom(type))
    {
      return null;
    }

    for (Type? currentType = type; currentType is not null; currentType = currentType.BaseType)
    {
      if (currentType.IsGenericType
        && string.Equals(currentType.Namespace, typeof(IOneOf).Namespace, StringComparison.Ordinal))
      {
        return currentType.GetGenericArguments();
      }
    }

    return null;
  }

  private static Task TransformSchemaAsync
  (
    OpenApiSchema openApiSchema,
    OpenApiSchemaTransformerContext openApiSchemaTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    Type unionType = openApiSchemaTransformerContext.JsonTypeInfo.Type;
    Type[]? arms = Arms(unionType);
    if (arms is null)
    {
      return Task.CompletedTask;
    }

    List<IOpenApiSchema> oneOf = [];
    for (int index = 0; index < arms.Length; index++)
    {
      string member = $"asT{index}";
      IOpenApiSchema? armOpenApiSchema = openApiSchema.Properties?
        .FirstOrDefault(keyValuePair => string.Equals(keyValuePair.Key, member, StringComparison.OrdinalIgnoreCase))
        .Value;
      if (armOpenApiSchema is null)
      {
        throw new InvalidOperationException
        (
          $"OpenApiOneOf: the schema of {unionType} has no '{member}' member, so its arms cannot be "
          + "published as oneOf. The OneOf package or the serializer naming policy changed."
        );
      }

      oneOf.Add(armOpenApiSchema);
    }

    openApiSchema.Type = null;
    openApiSchema.Properties = null;
    openApiSchema.Required = null;
    openApiSchema.OneOf = oneOf;
    return Task.CompletedTask;
  }

  private static Task TransformOperationAsync
  (
    OpenApiOperation openApiOperation,
    OpenApiOperationTransformerContext openApiOperationTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    EndpointDefinition? endpointDefinition = openApiOperationTransformerContext.Description.ActionDescriptor.EndpointMetadata
      .OfType<EndpointDefinition>()
      .FirstOrDefault();
    Type[]? arms = Arms(endpointDefinition?.ResDtoType);
    int problemIndex = arms is null ? -1 : Array.IndexOf(arms, typeof(SharedProblemDetails));
    if (arms is null || problemIndex < 0)
    {
      return Task.CompletedTask;
    }

    IOpenApiSchema? problemOpenApiSchema = null;
    foreach (KeyValuePair<string, IOpenApiResponse> responseKeyValuePair in openApiOperation.Responses ?? [])
    {
      if (!IsStatusClass(responseKeyValuePair.Key, '2') || responseKeyValuePair.Value.Content is null)
      {
        continue;
      }

      foreach (OpenApiMediaType openApiMediaType in responseKeyValuePair.Value.Content.Values)
      {
        if (openApiMediaType.Schema is not OpenApiSchema { OneOf: { } union } || union.Count != arms.Length)
        {
          continue;
        }

        problemOpenApiSchema ??= union[problemIndex];
        List<IOpenApiSchema> success = [.. union.Where((_, index) => index != problemIndex)];
        openApiMediaType.Schema = success.Count == 1 ? success[0] : new OpenApiSchema { OneOf = success };
      }
    }

    if (problemOpenApiSchema is null || openApiOperation.Responses is null)
    {
      throw new InvalidOperationException
      (
        $"OpenApiOneOf: {openApiOperationTransformerContext.Description.HttpMethod} /{openApiOperationTransformerContext.Description.RelativePath} returns "
        + $"{endpointDefinition!.ResDtoType} but no 2xx response carries a oneOf over its {arms.Length} arms, so "
        + "the problem arm cannot be published as problem+json. Check the endpoint's Produces metadata."
      );
    }

    foreach (KeyValuePair<string, IOpenApiResponse> keyValuePair in openApiOperation.Responses)
    {
      if ((IsStatusClass(keyValuePair.Key, '4') || IsStatusClass(keyValuePair.Key, '5'))
        && keyValuePair.Value.Content is IDictionary<string, IOpenApiMediaType> content
        && content.TryGetValue(ProblemJson, out IOpenApiMediaType? mediaTypeOpenApiMediaType)
        && mediaTypeOpenApiMediaType is OpenApiMediaType concreteOpenApiMediaType)
      {
        concreteOpenApiMediaType.Schema = problemOpenApiSchema;
      }
    }

    if (!openApiOperation.Responses.ContainsKey(DefaultResponse))
    {
      openApiOperation.Responses[DefaultResponse] = new OpenApiResponse
      {
        Description = "Problem details. The status is the problem's own status, 400 when the handler sets none.",
        Content = new Dictionary<string, IOpenApiMediaType>
        {
          [ProblemJson] = new OpenApiMediaType { Schema = problemOpenApiSchema }
        }
      };
    }

    return Task.CompletedTask;
  }

  private static bool IsStatusClass(string responseKey, char first) =>
    responseKey.Length == 3 && responseKey[0] == first;
}
