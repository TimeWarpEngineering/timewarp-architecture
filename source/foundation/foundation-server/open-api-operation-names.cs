#region Purpose
// Names and summarizes every OpenAPI operation from its contract's [Operation], fills member
// descriptions generation leaves empty, and checks the result when the document is built.
#endregion

#region Design
// The contracts generator copies [Operation] onto the request partial as the
// OperationName and OperationDescription constants. FastEndpoints writes the endpoint name
// (namespace plus class name) as the operationId, so the operation transformer replaces it with
// OperationName and sets summary to OperationDescription. A hand-written endpoint whose request
// is not a contract (EndpointWithoutRequest) adds OpenApiOperationName metadata instead, and that
// metadata wins over the request type. The transformer registers after OpenApiDeleteRequestBody,
// so a parameter that transformer moved to the query string gets a description too.
// Descriptions: a parameter with none gets its request property's [Description], else the
// [Description] on the same-named property of an interface the request implements (an I*Details
// interface is the shared source of those members). A schema property left without a description
// gets the interface text the same way (OpenApiMemberDescription). No XML doc comment is read. The schema transformer
// registers before OpenApiOneOf, because a schema transformer after it never reaches the types
// inside a response. A $ref property keeps its description in x-ref-description metadata, the
// key FastEndpoints writes, so the reference sibling carries it.
// The document check registers last. It fails the build of the document when two operations
// share an operationId, or when a description quotes (in backticks) an operation id that no
// operation has. Prose names an operation as `roles.list`, so a renamed or removed operation
// cannot leave a stale reference behind. It does not require a summary or the
// <resource>.<action> shape (lower case, dot-separated, kebab segments) on every operation:
// test hosts publish probe endpoints with no contract, so that rule is a test on the real
// web-server document (open-api-operation-names-tests.cs), next to TWA0035 on the contracts.
#endregion

namespace TimeWarp.Foundation;

internal static partial class OpenApiOperationNames
{
  internal const string OperationNameConstant = "OperationName";
  internal const string OperationDescriptionConstant = "OperationDescription";

  internal static void RegisterSchemaDescriptions(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddSchemaTransformer(DescribeSchemaAsync);
  }

  internal static void Register(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddOperationTransformer(NameOperationAsync);
  }

  internal static void RegisterDocumentCheck(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddDocumentTransformer
    (
      (openApiDocument, openApiDocumentTransformerContext, cancellationToken) =>
      {
        _ = openApiDocumentTransformerContext;
        _ = cancellationToken;
        CheckDocument(openApiDocument);
        return Task.CompletedTask;
      }
    );
  }

  internal static bool IsOperationId(string? operationId) =>
    operationId is not null && OperationIdPattern().IsMatch(operationId);

  internal static IEnumerable<string> QuotedOperationIds(string? text)
  {
    if (string.IsNullOrEmpty(text))
    {
      yield break;
    }

    foreach (Match match in QuotedPattern().Matches(text))
    {
      string quoted = match.Groups[1].Value;
      if (IsOperationId(quoted))
      {
        yield return quoted;
      }
    }
  }

  internal static string? Constant(Type? type, string name)
  {
    FieldInfo? fieldInfo = type?.GetField(name, BindingFlags.Public | BindingFlags.Static);
    return fieldInfo is { IsLiteral: true } && fieldInfo.GetRawConstantValue() is string value
      && !string.IsNullOrWhiteSpace(value)
      ? value
      : null;
  }

  private static Task NameOperationAsync
  (
    OpenApiOperation openApiOperation,
    OpenApiOperationTransformerContext openApiOperationTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    IList<object> metadata = openApiOperationTransformerContext.Description.ActionDescriptor.EndpointMetadata;
    EndpointDefinition? endpointDefinition = metadata.OfType<EndpointDefinition>().FirstOrDefault();
    Type? requestType = endpointDefinition?.ReqDtoType;

    OpenApiOperationName? namedOpenApiOperationName = metadata.OfType<OpenApiOperationName>().LastOrDefault();
    string? name = namedOpenApiOperationName?.Name ?? Constant(requestType, OperationNameConstant);
    string? summary = namedOpenApiOperationName?.Description ?? Constant(requestType, OperationDescriptionConstant);
    if (name is not null)
    {
      openApiOperation.OperationId = name;
    }

    if (summary is not null)
    {
      openApiOperation.Summary = summary;
    }

    if (requestType is not null)
    {
      DescribeParameters(openApiOperation, requestType);
    }

    return Task.CompletedTask;
  }

  private static void DescribeParameters(OpenApiOperation openApiOperation, Type requestType)
  {
    foreach (IOpenApiParameter candidateOpenApiParameter in openApiOperation.Parameters ?? [])
    {
      if (candidateOpenApiParameter is not OpenApiParameter openApiParameter
        || !string.IsNullOrWhiteSpace(openApiParameter.Description)
        || string.IsNullOrEmpty(openApiParameter.Name))
      {
        continue;
      }

      PropertyInfo? propertyInfo = requestType.GetProperty
      (
        openApiParameter.Name,
        BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase
      );
      if (propertyInfo is not null && OpenApiMemberDescription.Text(propertyInfo) is { } summary)
      {
        openApiParameter.Description = summary;
      }
    }
  }

  private static Task DescribeSchemaAsync
  (
    OpenApiSchema openApiSchema,
    OpenApiSchemaTransformerContext openApiSchemaTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = cancellationToken;
    if (openApiSchemaTransformerContext.JsonPropertyInfo?.AttributeProvider is not PropertyInfo propertyInfo)
    {
      return Task.CompletedTask;
    }

    bool isReference = openApiSchema.Metadata?.TryGetValue("x-schema-id", out object? id) == true
      && id is string { Length: > 0 };
    if (isReference)
    {
      if (openApiSchema.Metadata!.ContainsKey("x-ref-description"))
      {
        return Task.CompletedTask;
      }
    }
    else if (!string.IsNullOrWhiteSpace(openApiSchema.Description))
    {
      return Task.CompletedTask;
    }

    string? summary = OpenApiMemberDescription.Text(propertyInfo);
    if (summary is null)
    {
      return Task.CompletedTask;
    }

    if (isReference)
    {
      openApiSchema.Metadata!["x-ref-description"] = summary;
    }
    else
    {
      openApiSchema.Description = summary;
    }

    return Task.CompletedTask;
  }

  private static void CheckDocument(OpenApiDocument openApiDocument)
  {
    List<string> problems = [];
    Dictionary<string, string> operationIds = new(StringComparer.Ordinal);
    List<(string Where, string? Text)> texts =
    [
      ("info.description", openApiDocument.Info?.Description),
    ];

    foreach (KeyValuePair<string, IOpenApiPathItem> pathKeyValuePair in openApiDocument.Paths ?? [])
    {
      foreach (KeyValuePair<HttpMethod, OpenApiOperation> entryKeyValuePair in pathKeyValuePair.Value.Operations ?? [])
      {
        string where = entryKeyValuePair.Key.Method.ToUpperInvariant() + " " + pathKeyValuePair.Key;
        OpenApiOperation openApiOperation = entryKeyValuePair.Value;
        if (!string.IsNullOrEmpty(openApiOperation.OperationId) && !operationIds.TryAdd(openApiOperation.OperationId, where))
        {
          problems.Add(where + " repeats operationId '" + openApiOperation.OperationId + "' from " + operationIds[openApiOperation.OperationId!]);
        }

        texts.Add((where + " summary", openApiOperation.Summary));
        texts.Add((where + " description", openApiOperation.Description));
        texts.Add((where + " request body", openApiOperation.RequestBody?.Description));
        foreach (IOpenApiParameter openApiParameter in openApiOperation.Parameters ?? [])
        {
          texts.Add((where + " parameter " + openApiParameter.Name, openApiParameter.Description));
        }

        foreach (KeyValuePair<string, IOpenApiResponse> responseKeyValuePair in openApiOperation.Responses ?? [])
        {
          texts.Add((where + " response " + responseKeyValuePair.Key, responseKeyValuePair.Value.Description));
        }
      }
    }

    foreach (OpenApiTag openApiTag in openApiDocument.Tags ?? new HashSet<OpenApiTag>())
    {
      texts.Add(("tag " + openApiTag.Name, openApiTag.Description));
    }

    foreach (KeyValuePair<string, IOpenApiSecurityScheme> schemeKeyValuePair in openApiDocument.Components?.SecuritySchemes ?? new Dictionary<string, IOpenApiSecurityScheme>())
    {
      texts.Add(("security scheme " + schemeKeyValuePair.Key, schemeKeyValuePair.Value.Description));
    }

    foreach (KeyValuePair<string, IOpenApiSchema> schemaKeyValuePair in openApiDocument.Components?.Schemas ?? new Dictionary<string, IOpenApiSchema>())
    {
      texts.Add(("schema " + schemaKeyValuePair.Key, schemaKeyValuePair.Value.Description));
      foreach (KeyValuePair<string, IOpenApiSchema> propertyKeyValuePair in schemaKeyValuePair.Value.Properties ?? new Dictionary<string, IOpenApiSchema>())
      {
        texts.Add(("schema " + schemaKeyValuePair.Key + "." + propertyKeyValuePair.Key, propertyKeyValuePair.Value.Description));
      }
    }

    foreach ((string where, string? text) in texts)
    {
      foreach (string quoted in QuotedOperationIds(text))
      {
        if (!operationIds.ContainsKey(quoted))
        {
          problems.Add(where + " quotes `" + quoted + "`, which is not an operationId in this document");
        }
      }
    }

    if (problems.Count > 0)
    {
      throw new InvalidOperationException
      (
        "OpenApiOperationNames: " + string.Join("; ", problems)
        + ". Quote only operation ids this document has, and give each operation its own"
        + " [Operation(\"<resource>.<action>\")] name (a hand-written endpoint adds OpenApiOperationName metadata)."
      );
    }
  }

  [GeneratedRegex("^[a-z][a-z0-9]*(?:-[a-z0-9]+)*(?:\\.[a-z][a-z0-9]*(?:-[a-z0-9]+)*)+$", RegexOptions.CultureInvariant)]
  private static partial Regex OperationIdPattern();

  [GeneratedRegex("`([^`\\s]+)`", RegexOptions.CultureInvariant)]
  private static partial Regex QuotedPattern();
}
