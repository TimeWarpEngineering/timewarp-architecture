#region Purpose
// Publishes raw file request and response bodies in the OpenAPI document as binary, not JSON.
#endregion

#region Design
// A file upload's body is the file and a file download writes the bytes, but FastEndpoints
// describes both as the JSON DTO. A generated client then POSTs JSON and JSON-parses an image.
// The operation transformer finds those operations from the contract markers, not the route:
// The request type implements IFileUploadRequest. Each request media type gets the schema
//   {type: string, format: binary}. The media types are the endpoint's accepts metadata, which is
//   also what the host checks for 415. An upload that still accepts application/json throws,
//   naming the endpoint: HttpApiService never sends one. The file name travels in X-File-Name
//   (FileUploadHeaders), so a required header parameter is added. The header is percent-encoded
//   and the limit applies after decoding, so the limit is in the description, not maxLength: a
//   maxLength would refuse a short name whose encoding is long. The 413 problem is added beside
//   the other problem responses.
// A success arm of the response type has a Stream property. Each 2xx response loses its JSON
//   content and gets one binary entry per FileContentMetadata media type, or
//   application/octet-stream when the endpoint declares none, plus the Content-Disposition header.
// FileContentMetadata carries the feature's limits, because foundation-server cannot reference
// the feature's rules class.
//
// The document transformer removes the components only a replaced body used: the Stream schema
// and every component that reaches it. One still reachable from an operation stays, so a JSON
// operation that carries a Stream keeps its schema and the OpenApiBinaryContent_ test finds it.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiBinaryContent
{
  private const string Json = "application/json";
  private const string OctetStream = "application/octet-stream";
  private const string ContentDisposition = "Content-Disposition";
  private const string SchemaIdKey = "x-schema-id";
  private const string TooLargeStatus = "413";

  internal static void Register(OpenApiOptions openApiOptions)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    openApiOptions.AddOperationTransformer(TransformOperationAsync);
    openApiOptions.AddDocumentTransformer(RemoveStreamComponentsAsync);
  }

  internal static bool IsFileUpload(Type? type) =>
    type is not null && typeof(IFileUploadRequest).IsAssignableFrom(type);

  internal static bool IsFileDownload(Type? responseType)
  {
    if (responseType is null)
    {
      return false;
    }

    Type[] arms = OpenApiOneOf.Arms(responseType) ?? [responseType];
    return arms.Any(static armType => armType != typeof(SharedProblemDetails) && HasStream(armType));
  }

  private static bool HasStream(Type type) =>
    type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
      .Any(static propertyInfo => typeof(Stream).IsAssignableFrom(propertyInfo.PropertyType));

  private static async Task TransformOperationAsync
  (
    OpenApiOperation openApiOperation,
    OpenApiOperationTransformerContext openApiOperationTransformerContext,
    CancellationToken cancellationToken
  )
  {
    EndpointDefinition? endpointDefinition = openApiOperationTransformerContext.Description.ActionDescriptor.EndpointMetadata
      .OfType<EndpointDefinition>()
      .FirstOrDefault();
    if (endpointDefinition is null)
    {
      return;
    }

    FileContentMetadata? fileContentMetadata = openApiOperationTransformerContext.Description.ActionDescriptor.EndpointMetadata
      .OfType<FileContentMetadata>()
      .FirstOrDefault();
    if (IsFileUpload(endpointDefinition.ReqDtoType))
    {
      await TransformUploadAsync(openApiOperation, openApiOperationTransformerContext, fileContentMetadata, cancellationToken).ConfigureAwait(false);
    }

    if (IsFileDownload(endpointDefinition.ResDtoType))
    {
      TransformDownload(openApiOperation, fileContentMetadata);
    }
  }

  private static async Task TransformUploadAsync
  (
    OpenApiOperation openApiOperation,
    OpenApiOperationTransformerContext openApiOperationTransformerContext,
    FileContentMetadata? fileContentMetadata,
    CancellationToken cancellationToken
  )
  {
    string label = $"{openApiOperationTransformerContext.Description.HttpMethod} /{openApiOperationTransformerContext.Description.RelativePath}";
    List<string> mediaTypes = [.. openApiOperation.RequestBody?.Content?.Keys ?? []];
    if (mediaTypes.Any(IsJson))
    {
      throw new InvalidOperationException
      (
        $"OpenApiBinaryContent: {label} takes an IFileUploadRequest but accepts {Json}. The body is the "
        + "file; clear the default accepts metadata and declare the file's media types."
      );
    }

    if (mediaTypes.Count == 0)
    {
      mediaTypes.Add(OctetStream);
    }

    openApiOperation.RequestBody = new OpenApiRequestBody
    {
      Description = "The file bytes. Content-Type is the file's media type.",
      Required = true,
      Content = BinaryContent(mediaTypes)
    };

    if (openApiOperation.Parameters?.IsReadOnly != false)
    {
      openApiOperation.Parameters = openApiOperation.Parameters is null ? [] : [.. openApiOperation.Parameters];
    }

    string limit = fileContentMetadata?.MaxFileNameLength is int maxLength
      ? $" At most {maxLength} characters after decoding."
      : string.Empty;
    openApiOperation.Parameters.Add
    (
      new OpenApiParameter
      {
        Name = FileUploadHeaders.FileName,
        In = ParameterLocation.Header,
        Required = true,
        Description = "Original file name without a directory, percent-encoded." + limit,
        Schema = new OpenApiSchema { Type = JsonSchemaType.String, MinLength = 1 }
      }
    );

    openApiOperation.Responses ??= [];
    if (!openApiOperation.Responses.ContainsKey(TooLargeStatus))
    {
      string size = fileContentMetadata?.MaxBytes is long maxBytes ? $" of {maxBytes} bytes" : string.Empty;
      OpenApiResponse tooLargeOpenApiResponse = new() { Description = $"The file is larger than the limit{size}." };
      OpenApiProblemDetails.SetContent
      (
        tooLargeOpenApiResponse,
        await OpenApiProblemDetails.ReferenceAsync(openApiOperationTransformerContext, cancellationToken).ConfigureAwait(false)
      );
      openApiOperation.Responses[TooLargeStatus] = tooLargeOpenApiResponse;
    }
  }

  private static void TransformDownload(OpenApiOperation openApiOperation, FileContentMetadata? fileContentMetadata)
  {
    List<string> mediaTypes = fileContentMetadata is { ContentTypes.Count: > 0 } ? [.. fileContentMetadata.ContentTypes] : [OctetStream];
    foreach (KeyValuePair<string, IOpenApiResponse> responseKeyValuePair in openApiOperation.Responses ?? [])
    {
      if (responseKeyValuePair.Key.Length != 3 || responseKeyValuePair.Key[0] != '2' || responseKeyValuePair.Value is not OpenApiResponse successOpenApiResponse)
      {
        continue;
      }

      successOpenApiResponse.Description = "The file bytes. Content-Type is the file's media type.";
      successOpenApiResponse.Content = BinaryContent(mediaTypes);
      successOpenApiResponse.Headers ??= new Dictionary<string, IOpenApiHeader>(StringComparer.OrdinalIgnoreCase);
      successOpenApiResponse.Headers[ContentDisposition] = new OpenApiHeader
      {
        Description = "inline or attachment, with the file name in filename and the UTF-8 name in filename*.",
        Required = true,
        Schema = new OpenApiSchema { Type = JsonSchemaType.String }
      };
    }
  }

  private static Dictionary<string, IOpenApiMediaType> BinaryContent(IEnumerable<string> mediaTypes)
  {
    Dictionary<string, IOpenApiMediaType> content = new(StringComparer.OrdinalIgnoreCase);
    foreach (string mediaType in mediaTypes)
    {
      content[mediaType] = new OpenApiMediaType
      {
        Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
      };
    }

    return content;
  }

  private static bool IsJson(string mediaType) =>
    mediaType.StartsWith(Json, StringComparison.OrdinalIgnoreCase)
    || mediaType.Contains("+json", StringComparison.OrdinalIgnoreCase)
    || string.Equals(mediaType, "*/*", StringComparison.Ordinal);

  private static async Task RemoveStreamComponentsAsync
  (
    OpenApiDocument openApiDocument,
    OpenApiDocumentTransformerContext openApiDocumentTransformerContext,
    CancellationToken cancellationToken
  )
  {
    IDictionary<string, IOpenApiSchema>? components = openApiDocument.Components?.Schemas;
    if (components is null || components.Count == 0)
    {
      return;
    }

    OpenApiSchema streamOpenApiSchema = await openApiDocumentTransformerContext
      .GetOrCreateSchemaAsync(typeof(Stream), parameterDescription: null, cancellationToken)
      .ConfigureAwait(false);
    if (streamOpenApiSchema.Metadata?.TryGetValue(SchemaIdKey, out object? value) != true
      || value is not string streamId
      || !components.ContainsKey(streamId))
    {
      return;
    }

    Dictionary<string, HashSet<string>> edges = new(StringComparer.Ordinal);
    foreach (KeyValuePair<string, IOpenApiSchema> componentKeyValuePair in components)
    {
      HashSet<string> references = new(StringComparer.Ordinal);
      OpenApiProblemDetails.CollectReferences(componentKeyValuePair.Value, references, componentKeyValuePair.Key);
      edges[componentKeyValuePair.Key] = references;
    }

    HashSet<string> carriesStream = new(StringComparer.Ordinal) { streamId };
    bool grew = true;
    while (grew)
    {
      grew = false;
      foreach (KeyValuePair<string, HashSet<string>> edgeKeyValuePair in edges)
      {
        if (!carriesStream.Contains(edgeKeyValuePair.Key) && edgeKeyValuePair.Value.Overlaps(carriesStream))
        {
          carriesStream.Add(edgeKeyValuePair.Key);
          grew = true;
        }
      }
    }

    HashSet<string> reachable = new(StringComparer.Ordinal);
    foreach (KeyValuePair<string, IOpenApiPathItem> pathKeyValuePair in openApiDocument.Paths ?? [])
    {
      foreach (OpenApiOperation openApiOperation in pathKeyValuePair.Value.Operations?.Values ?? Enumerable.Empty<OpenApiOperation>())
      {
        OpenApiProblemDetails.CollectOperationReferences(openApiOperation, reachable);
      }
    }

    Queue<string> pending = new(reachable);
    while (pending.TryDequeue(out string? id))
    {
      foreach (string child in edges.GetValueOrDefault(id) ?? [])
      {
        if (reachable.Add(child))
        {
          pending.Enqueue(child);
        }
      }
    }

    foreach (string id in carriesStream.Where(id => !reachable.Contains(id)))
    {
      components.Remove(id);
    }
  }
}
